# Handoff: Paper Input Specification (CLI and File I/O)

## Status

`Program.cs` currently uses a hardcoded sample paper as a string literal (lines 40-67). There is no way to specify an input file, journal, format, or output path from the command line. This handoff covers adding proper CLI argument parsing and file I/O.

## Prerequisites for the AI Agent

Read these before writing any code:
- `docs/ARCHITECTURE.md` — entry point and DI setup
- `docs/AGENTS.md` — build commands, conventions, library docs
- `src/TheOrthogonizer/Program.cs` — complete current entry point (200 lines)
- `src/TheOrthogonizer/Models/DocumentModels.cs` — `DocumentInput`, `DocumentFormat`, `DocumentMetadata`
- `src/TheOrthogonizer/Config.cs` — `ReviewerConfig`
- [System.CommandLine documentation](https://learn.microsoft.com/en-us/dotnet/standard/commandline/)

## Recommended Library: System.CommandLine

`System.CommandLine` v2.0.7 is the official Microsoft CLI library. It provides:
- POSIX + Windows argument conventions
- Auto-generated `--help` and `--version`
- Built-in validation (required args, type parsing, enum parsing)
- Async handler support with `CancellationToken`
- Tab completion via `dotnet-suggest`

**NuGet package:**
```xml
<PackageReference Include="System.CommandLine" Version="2.0.7" />
```

Verify this version exists on nuget.org before adding.

Note: `System.CommandLine` targets `net8.0` + `netstandard2.0`, which is compatible with `net10.0`.

## CLI Design

```
the-orthogonizer <file> [options]

Arguments:
  <file>                    Path to the paper file to review

Options:
  -j, --journal <id>        Journal style preset (ieee, acm, apa) [default: default]
  -f, --format <format>     Document format (LaTeX, PlainText, Docx) [default: PlainText]
  -o, --output <path>       Output file for annotated document
  -c, --config <path>       JSON config file (overrides defaults)
  --model <model>           LLM model name [default: gpt-4o]
  --auto-approve-below <s>  Severity threshold for auto-approve (Critical, Major, Minor, Suggestion)
  --version                 Show version information
  -?, -h, --help            Show help and usage information
```

Examples:
```bash
# Review a plaintext paper with defaults
dotnet run -- paper.txt --journal ieee

# Review a LaTeX paper with output
dotnet run -- paper.tex --journal acm --format LaTeX --output annotated.tex

# Review with custom auto-approve threshold
dotnet run -- paper.txt --auto-approve-below Major

# Pipe from stdin (no <file> argument)
cat paper.txt | dotnet run -- --journal ieee
```

## What to Implement

### 1. Add System.CommandLine Package

Add to `TheOrthogonizer.csproj`:
```xml
<PackageReference Include="System.CommandLine" Version="2.0.7" />
```

### 2. Rewrite `Program.cs`

Replace the current `Main` method with `System.CommandLine` setup. Follow the existing patterns for DI setup and pipeline execution — just change the input source.

```csharp
using System.CommandLine;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;
using TheOrthogonizer.Providers.Plaintext;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace TheOrthogonizer;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        // --- Define CLI ---
        var fileArgument = new Argument<FileInfo?>(
            name: "file",
            description: "Path to the paper file to review. Omit to use the built-in demo paper.")
        {
            Arity = ArgumentArity.ZeroOrOne
        };

        var journalOption = new Option<string>(
            aliases: ["--journal", "-j"],
            description: "Journal style preset",
            getDefaultValue: () => "default");

        var formatOption = new Option<DocumentFormat>(
            aliases: ["--format", "-f"],
            description: "Document format",
            getDefaultValue: () => DocumentFormat.PlainText);

        var outputOption = new Option<FileInfo?>(
            aliases: ["--output", "-o"],
            description: "Output file path for annotated document");

        var configOption = new Option<FileInfo?>(
            aliases: ["--config", "-c"],
            description: "JSON configuration file");

        var modelOption = new Option<string>(
            aliases: ["--model"],
            description: "LLM model name",
            getDefaultValue: () => "gpt-4o");

        var severityOption = new Option<FindingSeverity>(
            aliases: ["--auto-approve-below"],
            description: "Severity threshold for auto-approval",
            getDefaultValue: () => FindingSeverity.Major);

        var rootCommand = new RootCommand(
            "The Orthogonizer — AI-powered academic paper review and annotation")
        {
            fileArgument,
            journalOption,
            formatOption,
            outputOption,
            configOption,
            modelOption,
            severityOption
        };

        rootCommand.SetHandler(
            async (file, journal, format, output, config, model, severity) =>
            {
                await RunReviewAsync(file, journal, format, output, config, model, severity);
            },
            fileArgument,
            journalOption,
            formatOption,
            outputOption,
            configOption,
            modelOption,
            severityOption);

        return await rootCommand.InvokeAsync(args);
    }

    private static async Task RunReviewAsync(
        FileInfo? file,
        string journal,
        DocumentFormat format,
        FileInfo? output,
        FileInfo? config,
        string model,
        FindingSeverity severity)
    {
        // --- Build DI ---
        var services = new ServiceCollection();

        var reviewerConfig = new ReviewerConfig
        {
            DocumentProvider = format == DocumentFormat.Latex ? "latex" : "plaintext",
            DefaultJournalId = journal,
            AutoApproveBelowSeverity = severity
        };

        // If config file provided, overlay on defaults
        if (config?.Exists == true)
        {
            var configJson = await File.ReadAllTextAsync(config.FullName);
            var fileConfig = JsonSerializer.Deserialize<ReviewerConfig>(configJson);
            if (fileConfig != null)
                reviewerConfig = fileConfig;
        }

        services.AddSingleton(reviewerConfig);

        // Format-aware provider registration
        // (When LaTeX providers exist, switch to them for format == LaTeX)
        services.AddSingleton<IDocumentParser, PlaintextDocumentParser>();
        services.AddSingleton<ISectionSegmenter, PlaintextSectionSegmenter>();
        services.AddSingleton<IAnnotationEngine, PlaintextAnnotationEngine>();
        services.AddSingleton<IDocumentSerializer, PlaintextSerializer>();

        // Stubs or real implementations (replace these as other handoffs are completed)
        services.AddSingleton<IReferenceValidator, StubReferenceValidator>();

        var journalConfig = GetJournalConfig(journal);
        services.AddSingleton(journalConfig);
        services.AddSingleton<IStyleGuidelineRepository>(
            _ => new StubStyleGuidelineRepository(journalConfig));

        services.AddSingleton<IChatClient, StubChatClient>();
        services.AddSingleton<ReviewerOrchestrator>();

        var provider = services.BuildServiceProvider();
        var orchestrator = provider.GetRequiredService<ReviewerOrchestrator>();

        // --- Read input ---
        byte[] content;
        string filename;
        string documentId;

        if (file?.Exists == true)
        {
            content = await File.ReadAllBytesAsync(file.FullName);
            filename = file.Name;
            documentId = Path.GetFileNameWithoutExtension(file.Name);
        }
        else if (!Console.IsInputRedirected)
        {
            // Use demo paper
            Console.WriteLine("No input file specified. Using built-in demo paper.");
            content = System.Text.Encoding.UTF8.GetBytes(DemoPaper);
            filename = "demo.txt";
            documentId = "demo-paper";
        }
        else
        {
            // Read from stdin
            using var stdin = Console.OpenStandardInput();
            using var ms = new MemoryStream();
            await stdin.CopyToAsync(ms);
            content = ms.ToArray();
            filename = "stdin.txt";
            documentId = "stdin-paper";
        }

        // --- Run pipeline ---
        var input = new DocumentInput
        {
            Content = content,
            Filename = filename,
            DocumentId = documentId,
            Format = format,
            Metadata = new DocumentMetadata
            {
                Title = documentId,
                JournalId = journal,
                SubmittedAt = DateTime.UtcNow
            }
        };

        Console.WriteLine($"Reviewing {filename} ({content.Length} bytes)...");
        Console.WriteLine($"Journal: {journal}, Format: {format}");

        var result = await orchestrator.ReviewAsync(input);

        // --- Write output ---
        Console.WriteLine($"\nDocument: {result.DocumentId}");
        Console.WriteLine($"Annotations: {result.Annotations.Count}");
        Console.WriteLine($"Applied at: {result.AppliedAt}");

        foreach (var ann in result.Annotations)
        {
            Console.WriteLine($"  [{ann.Type}] {ann.SectionId}: {ann.Text[..Math.Min(ann.Text.Length, 120)]}");
        }

        if (output != null)
        {
            await File.WriteAllBytesAsync(output.FullName, result.DocumentBytes);
            Console.WriteLine($"\nAnnotated document written to {output.FullName}");
        }
        else
        {
            Console.WriteLine("\n--- Annotated Document Preview ---");
            var preview = System.Text.Encoding.UTF8.GetString(result.DocumentBytes);
            Console.WriteLine(preview[..Math.Min(preview.Length, 2000)]);
        }
    }

    private static JournalStyleConfig GetJournalConfig(string journalId)
    {
        return journalId.ToLowerInvariant() switch
        {
            "ieee" => JournalPresets.IEEE(),
            "acm" => JournalPresets.ACM() ?? JournalPresets.IEEE(),
            "apa" => JournalPresets.APA() ?? JournalPresets.IEEE(),
            _ => JournalPresets.IEEE()
        };
    }

    private const string DemoPaper = """
        Abstract
        This paper presents a novel approach to neural network pruning.

        Introduction
        Deep learning models have grown significantly in size, necessitating
        compression techniques for practical deployment.

        Related Work
        Previous work on network pruning falls into structured and unstructured
        categories, each with distinct trade-offs.

        Methodology
        We propose a gradient-based pruning method that identifies redundant
        parameters during training and removes them without retraining.

        Results
        Our method achieves 90% sparsity on ResNet-50 with less than 1% accuracy
        degradation compared to the dense baseline.

        Discussion
        The results demonstrate that gradient-based pruning outperforms magnitude-based
        pruning across all tested architectures.

        Conclusion
        We have shown that gradient-based pruning is an effective compression technique
        suitable for production deployment of large neural networks.
        """;
}

// Keep existing stub classes and JournalPresets unchanged below this point
// StubChatClient, StubStyleGuidelineRepository, StubReferenceValidator, JournalPresets
```

### 3. Keep Existing Stub Classes

All existing stubs (`StubChatClient`, `StubStyleGuidelineRepository`, `StubReferenceValidator`, `JournalPresets`) remain unchanged at the bottom of `Program.cs`. They are still needed until the other handoffs are completed.

### 4. Add ACM and APA Journal Presets (optional)

If the `GetJournalConfig` switch references ACM/APA, add corresponding presets to the `JournalPresets` class:

```csharp
public static JournalStyleConfig ACM() => new()
{
    JournalId = "acm",
    JournalName = "ACM Transactions on Example",
    CitationFormat = CitationFormat.ACM,
    MaxPages = 14,
    RequiredSections =
    [
        SectionType.Abstract,
        SectionType.Introduction,
        SectionType.Methodology,
        SectionType.Results,
        SectionType.Discussion,
        SectionType.Conclusion,
        SectionType.References
    ],
    RequiredStatements = ["CCS Concepts", "Additional Key Words and Phrases"]
};

public static JournalStyleConfig APA() => new()
{
    JournalId = "apa",
    JournalName = "APA Journal Example",
    CitationFormat = CitationFormat.APA,
    MaxPages = 20,
    RequiredSections =
    [
        SectionType.Abstract,
        SectionType.Introduction,
        SectionType.Methodology,
        SectionType.Results,
        SectionType.Discussion,
        SectionType.Conclusion,
        SectionType.References
    ],
    RequiredStatements = ["Data Availability", "Conflict of Interest"]
};
```

## Input Source Priority

1. If `--file` argument provided and file exists → read from file
2. If `--file` argument provided but file missing → error: file not found
3. If no `--file` and stdin is redirected → read from stdin
4. If no `--file` and stdin is a terminal → use built-in demo paper

## What NOT to Do

- Do NOT remove the demo paper string — keep it as fallback
- Do NOT remove stub classes — they're still needed until other handoffs replace them
- Do NOT change `ReviewerOrchestrator.ReviewAsync` signature — it takes `DocumentInput`
- Do NOT add ASP.NET hosting or web frameworks
- Do NOT add interactive prompts for missing values — use CLI args or env vars only

## Conventions to Follow

- Use `System.CommandLine` conventions: aliases with `--long` and `-s` for options, positional `<>` for arguments
- Return `int` from `Main` (0 = success, 1 = error)
- Keep DI setup in the same pattern as the original `Program.cs`
- All stubs remain in `Program.cs` as `internal sealed class`

## Verification

Build and test:

```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj

# Test with --help
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj -- --help

# Test with demo paper (no file)
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj

# Test with a file
echo "Abstract\nTest paper content." > /tmp/test.txt
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj -- /tmp/test.txt --journal ieee --format PlainText

# Test stdin
cat /tmp/test.txt | dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj -- --journal ieee
```

Expected: `--help` shows all options. Demo paper runs without file. File input reads correctly. Stdin input reads correctly.

using System.CommandLine;
using System.Text.Json;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;
using TheOrthogonizer.Providers.HumanReview;
using TheOrthogonizer.Providers.Latex;
using TheOrthogonizer.Providers.LLM;
using TheOrthogonizer.Providers.Plaintext;
using TheOrthogonizer.Providers.Reference;
using TheOrthogonizer.Providers.StyleGuidelines;
using TheOrthogonizer.Providers.StyleGuidelines.Data;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace TheOrthogonizer;

public static class Program
{
    public static int Main(string[] args)
    {
        var fileArgument = new Argument<FileInfo?>("file")
        {
            Description = "Path to the paper file to review. Omit to use the built-in demo paper.",
            Arity = ArgumentArity.ZeroOrOne
        };

        var journalOption = new Option<string>("--journal", "-j")
        {
            Description = "Journal style preset",
            DefaultValueFactory = _ => "default"
        };

        var formatOption = new Option<DocumentFormat>("--format", "-f")
        {
            Description = "Document format",
            DefaultValueFactory = _ => DocumentFormat.PlainText
        };

        var outputOption = new Option<FileInfo?>("--output", "-o")
        {
            Description = "Output file path for annotated document"
        };

        var configOption = new Option<FileInfo?>("--config", "-c")
        {
            Description = "JSON configuration file"
        };

        var modelOption = new Option<string>("--model")
        {
            Description = "LLM model name",
            DefaultValueFactory = _ => "gpt-4o"
        };

        var severityOption = new Option<FindingSeverity>("--auto-approve-below")
        {
            Description = "Severity threshold for auto-approval",
            DefaultValueFactory = _ => FindingSeverity.Minor
        };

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

        rootCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var file = parseResult.GetValue(fileArgument);
            var journal = parseResult.GetValue(journalOption)!;
            var format = parseResult.GetValue(formatOption);
            var output = parseResult.GetValue(outputOption);
            var config = parseResult.GetValue(configOption);
            var model = parseResult.GetValue(modelOption)!;
            var severity = parseResult.GetValue(severityOption);

            try
            {
                await RunReviewAsync(file, journal, format, output, config, model, severity);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });

        return rootCommand.Parse(args).Invoke();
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
        var services = new ServiceCollection();

        var reviewerConfig = new ReviewerConfig
        {
            DocumentProvider = format == DocumentFormat.Latex ? "latex" : "plaintext",
            DefaultJournalId = journal,
            AutoApproveBelowSeverity = severity
        };

        if (config?.Exists == true)
        {
            var configJson = await File.ReadAllTextAsync(config.FullName);
            var fileConfig = JsonSerializer.Deserialize<ReviewerConfig>(configJson);
            if (fileConfig != null)
                reviewerConfig = fileConfig;
        }

        if (!string.IsNullOrWhiteSpace(model))
            Environment.SetEnvironmentVariable("LLM_MODEL", model);

        services.AddSingleton(reviewerConfig);

        // Format-aware provider registration
        if (reviewerConfig.DocumentProvider == "latex")
        {
            services.AddSingleton<IDocumentParser, LatexDocumentParser>();
            services.AddSingleton<ISectionSegmenter, LatexSectionSegmenter>();
            services.AddSingleton<IAnnotationEngine, LatexAnnotationEngine>();
            services.AddSingleton<IDocumentSerializer, LatexSerializer>();
        }
        else
        {
            services.AddSingleton<IDocumentParser, PlaintextDocumentParser>();
            services.AddSingleton<ISectionSegmenter, PlaintextSectionSegmenter>();
            services.AddSingleton<IAnnotationEngine, PlaintextAnnotationEngine>();
            services.AddSingleton<IDocumentSerializer, PlaintextSerializer>();
        }

        // Reference validator (real implementation)
        services.AddHttpClient<IReferenceValidator, CrossrefReferenceValidator>()
            .AddResilienceHandler("reference-validation", builder =>
            {
                builder.AddTimeout(new HttpTimeoutStrategyOptions
                {
                    Timeout = TimeSpan.FromSeconds(15)
                });
            builder.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(1),
                    BackoffType = DelayBackoffType.Exponential
                });
            });

        // Style guideline repository (real implementation with journal-aware guidelines)
        var guidelines = GetJournalGuidelines(journal);
        var journalConfigs = new Dictionary<string, JournalStyleConfig>
        {
            ["ieee"] = JournalPresets.IEEE(),
            ["acm"] = JournalPresets.ACM(),
            ["apa"] = JournalPresets.APA()
        };
        var journalConfig = GetJournalConfig(journal);
        services.AddSingleton(journalConfig);
        services.AddSingleton<IStyleGuidelineRepository>(
            _ => new EmbeddedStyleGuidelineRepository(guidelines, journalConfigs));

        // LLM backend (real implementation — reads from env vars, falls back to stub)
        IChatClient chatClient;
        try
        {
            chatClient = Providers.LLM.ChatClientFactory.Create();
            Console.WriteLine($"LLM backend: {Environment.GetEnvironmentVariable("LLM_PROVIDER") ?? "openai"}");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Warning: {ex.Message}");
            Console.WriteLine("Falling back to stub LLM (all findings will be empty).");
            Console.WriteLine("Set OPENAI_API_KEY to use a real LLM.");
            chatClient = new StubChatClient();
        }
        services.AddSingleton(chatClient);

        // Human review callback (interactive console review)
        services.AddSingleton<IHumanReviewCallback>(
            sp => new ConsoleHumanReviewCallback(sp.GetRequiredService<ReviewerConfig>()));

        services.AddSingleton<ReviewerOrchestrator>();

        var provider = services.BuildServiceProvider();
        var orchestrator = provider.GetRequiredService<ReviewerOrchestrator>();

        byte[] content;
        string filename;
        string documentId;

        if (file?.Exists == true)
        {
            content = await File.ReadAllBytesAsync(file.FullName);
            filename = file.Name;
            documentId = Path.GetFileNameWithoutExtension(file.Name);
        }
        else if (file != null)
        {
            throw new FileNotFoundException($"File not found: {file.FullName}");
        }
        else if (!Console.IsInputRedirected)
        {
            Console.WriteLine("No input file specified. Using built-in demo paper.");
            content = System.Text.Encoding.UTF8.GetBytes(DemoPaper);
            filename = "demo.txt";
            documentId = "demo-paper";
        }
        else
        {
            using var stdin = Console.OpenStandardInput();
            using var ms = new MemoryStream();
            await stdin.CopyToAsync(ms);
            content = ms.ToArray();
            if (content.Length == 0)
            {
                Console.WriteLine("No piped input. Using built-in demo paper.");
                content = System.Text.Encoding.UTF8.GetBytes(DemoPaper);
                filename = "demo.txt";
                documentId = "demo-paper";
            }
            else
            {
                filename = "stdin.txt";
                documentId = "stdin-paper";
            }
        }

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
            "acm" => JournalPresets.ACM(),
            "apa" => JournalPresets.APA(),
            _ => JournalPresets.IEEE()
        };
    }

    private static IEnumerable<StyleGuidelineEntry> GetJournalGuidelines(string journalId)
    {
        return journalId.ToLowerInvariant() switch
        {
            "ieee" => IEEEGuidelines.All(),
            "acm" => ACMGuidelines.All(),
            "apa" => APAGuidelines.All(),
            _ => IEEEGuidelines.All()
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

internal sealed class StubChatClient : IChatClient
{
    public ChatClientMetadata Metadata => new("stub");

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, "[]"));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public void Dispose() { }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
}

internal sealed class StubStyleGuidelineRepository(JournalStyleConfig journalConfig)
    : IStyleGuidelineRepository
{
    public Task<List<StyleGuidelineEntry>> SearchAsync(
        string query, int topK = 5, CancellationToken ct = default)
    {
        return Task.FromResult(new List<StyleGuidelineEntry>
        {
            new()
            {
                EntryId = "sg-1",
                Category = "Formatting",
                Rule = "Section headings must use Title Case.",
                Example = "Methodology and Experimental Setup"
            }
        });
    }

    public Task<StyleGuidelineEntry?> GetEntryAsync(
        string entryId, CancellationToken ct = default)
    {
        return Task.FromResult<StyleGuidelineEntry?>(new StyleGuidelineEntry
        {
            EntryId = entryId,
            Category = "Formatting",
            Rule = "Section headings must use Title Case."
        });
    }

    public Task<JournalStyleConfig> GetJournalConfigAsync(
        string journalId, CancellationToken ct = default)
    {
        return Task.FromResult(journalConfig);
    }
}

internal sealed class StubReferenceValidator : IReferenceValidator
{
    public Task<ReferenceValidationResult> ValidateAsync(
        string rawCitation,
        CitationFormat expectedFormat,
        CancellationToken ct = default)
    {
        return Task.FromResult(new ReferenceValidationResult
        {
            CitationId = "ref-0",
            Exists = true,
            Doi = "10.1234/example"
        });
    }
}

public static class JournalPresets
{
    public static JournalStyleConfig IEEE() => new()
    {
        JournalId = "ieee",
        JournalName = "IEEE Transactions on Example",
        CitationFormat = CitationFormat.IEEE,
        MaxPages = 12,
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
        RequiredStatements = ["Data Availability"]
    };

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
            SectionType.RelatedWork,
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
}

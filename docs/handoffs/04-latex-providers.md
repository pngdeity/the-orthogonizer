# Handoff: LaTeX Document Providers

## Status

The `Providers/Latex/` directory exists but is empty. Only plaintext providers are implemented:
- `PlaintextDocumentParser` — `IDocumentParser`
- `PlaintextSectionSegmenter` — `ISectionSegmenter`
- `PlaintextAnnotationEngine` — `IAnnotationEngine`
- `PlaintextSerializer` — `IDocumentSerializer`

This handoff covers implementing all 4 providers for LaTeX `.tex` files.

## Prerequisites for the AI Agent

Read these before writing any code:
- `docs/ARCHITECTURE.md` — pipeline stages and interface contracts
- `docs/AGENTS.md` — build commands, conventions, library docs
- `src/TheOrthogonizer/Interfaces/IDocumentParser.cs` — `Parse(byte[] content, string documentId) → AcademicDocument`
- `src/TheOrthogonizer/Interfaces/ISectionSegmenter.cs` — `ExtractSections(AcademicDocument) → List<Section>`, `CreateBatches(List<Section>, int maxTokens) → List<SectionBatch>`
- `src/TheOrthogonizer/Interfaces/IAnnotationEngine.cs` — `ApplyAnnotationsAsync(AcademicDocument, FeedbackPlan, CancellationToken) → Task<AnnotatedDocument>`
- `src/TheOrthogonizer/Interfaces/IDocumentSerializer.cs` — `Serialize(AnnotatedDocument) → byte[]`
- `src/TheOrthogonizer/Models/DocumentModels.cs` — all model types
- `src/TheOrthogonizer/Providers/Plaintext/` — the existing 4 plaintext providers (study patterns!)
- [Pandoc documentation](https://pandoc.org/MANUAL.html)

## Recommended Approach: Pandoc + Regex Hybrid

There are **no production-grade .NET LaTeX parsers** on NuGet. The recommended v1 approach is:

1. **Pandoc** converts `.tex` → plain text
2. **Regex** extracts citations and structure metadata from original `.tex` **before** pandoc conversion
3. **Plaintext providers** handle the converted text (reuse existing infrastructure)
4. **LaTeX comment annotations** serialize findings back as `% REVIEW:` comments in the original `.tex`

### Pandoc Usage

Pandoc is a Haskell document converter with excellent LaTeX support. It must be installed as an external binary:

```bash
# Ubuntu/Debian
sudo apt install pandoc

# macOS
brew install pandoc

# Verify
pandoc --version
```

The C# code wraps pandoc via `System.Diagnostics.Process`:

```csharp
private static async Task<string> ConvertToPlainTextAsync(
    string texFilePath, CancellationToken ct)
{
    var psi = new ProcessStartInfo
    {
        FileName = "pandoc",
        Arguments = $"\"{texFilePath}\" -f latex+raw_tex -t plain --wrap=none -o -",
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };
    using var process = Process.Start(psi)
        ?? throw new InvalidOperationException("Failed to start pandoc");
    var output = await process.StandardOutput.ReadToEndAsync(ct);
    await process.WaitForExitAsync(ct);
    if (process.ExitCode != 0)
    {
        var error = await process.StandardError.ReadToEndAsync(ct);
        throw new InvalidOperationException(
            $"Pandoc failed with exit code {process.ExitCode}: {error}");
    }
    return output;
}
```

Pandoc flags explained:
- `-f latex+raw_tex` — input format LaTeX with raw TeX passthrough
- `-t plain` — output as plain text
- `--wrap=none` — no line wrapping (preserves paragraph structure)
- `-o -` — output to stdout

## What to Implement

### 1. `LatexDocumentParser.cs`

**Namespace:** `TheOrthogonizer.Providers.Latex`

**Strategy:**
1. Convert `.tex` bytes to string
2. Extract citations and structure via regex from original `.tex`
3. Write `.tex` to a temp file
4. Run pandoc to convert to plain text
5. Feed plain text through `PlaintextDocumentParser` (or duplicate its logic inline)
6. Return `AcademicDocument` with both plaintext-parsed sections AND LaTeX citation/position metadata

**Key regex patterns** (use C# 14 `[GeneratedRegex]` partial methods):
```csharp
[GeneratedRegex(@"\\section\*?\{(.+?)\}", RegexOptions.Singleline)]
private static partial Regex SectionRegex();

[GeneratedRegex(@"\\subsection\*?\{(.+?)\}", RegexOptions.Singleline)]
private static partial Regex SubsectionRegex();

[GeneratedRegex(@"\\cite\{(.+?)\}", RegexOptions.Singleline)]
private static partial Regex CiteRegex();

[GeneratedRegex(@"\\bibitem\{(.+?)\}", RegexOptions.Singleline)]
private static partial Regex BibitemRegex();

[GeneratedRegex(@"\\input\{(.+?)\}", RegexOptions.Singleline)]
private static partial Regex InputRegex();
```

**Handle `\input`/`\include`:** Resolve included files relative to the main `.tex` file, handle depth limit (max 5 levels to prevent loops), merge content before pandoc conversion.

**Citation extraction:** Match `\cite{key}` and `\bibitem{key}` patterns. Extract the citation key and surrounding context text. Populate `AcademicDocument.Citations`.

### 2. `LatexSectionSegmenter.cs`

**Option A: Reuse PlaintextSectionSegmenter.**
After `LatexDocumentParser` produces an `AcademicDocument` with `FullText` (pandoc-converted plain text), pass it through the existing `PlaintextSectionSegmenter`. The segmenter works on `AcademicDocument.FullText` and doesn't care about the original format.

This means `LatexSectionSegmenter` could be a thin wrapper or simply not needed — DI could resolve `PlaintextSectionSegmenter` for `ISectionSegmenter` regardless of format.

**Option B: LaTeX-specific segmenter.**
If you need LaTeX-specific section classification (e.g., recognizing `\begin{theorem}`, `\begin{lemma}`, `\begin{proof}` environments), implement a custom segmenter. This is only needed if standard sections (Abstract, Introduction, etc.) aren't sufficient.

**Recommendation:** Start with Option A (reuse `PlaintextSectionSegmenter`). Only build Option B if needed.

### 3. `LatexAnnotationEngine.cs`

After the human gate approves findings, annotate the original `.tex` file.

**Annotation format:** LaTeX comments are `% TEXT`. They don't render in the output and don't break compilation.

```csharp
// For a marginal comment (observation, suggestion):
// Insert as a comment before the affected section:
var annotation = $"% REVIEW [{item.Severity}] [{item.Type}]: {item.Description}\n";

// For an inline correction:
// Replace the affected text and add a comment noting the change:
var annotation = $@"% REVIEW [CORRECTION]: {item.Description}
{suggestedText}";
```

**Position tracking challenge:** The `AcademicDocument` produced by `LatexDocumentParser` has `Section.CharOffset` values from the *pandoc-converted plain text*, not the original `.tex`. To annotate the original `.tex`, you need:

1. During parsing, build a **position map**: `plaintext_char_index → original_tex_char_index`
2. When annotating, resolve section positions back to original `.tex` offsets
3. Insert annotations at correct `.tex` positions

This is the hardest part. For v1, a simpler approach:
- Insert annotations at section boundaries (after `\section{...}` line) using regex to find section positions
- Match affected text in the original `.tex` using string search
- Fall back to inserting all annotations at the end of the file as a `% REVIEW NOTES` section

### 4. `LatexSerializer.cs`

```csharp
namespace TheOrthogonizer.Providers.Latex;

public sealed class LatexSerializer : IDocumentSerializer
{
    public byte[] Serialize(AnnotatedDocument document)
    {
        // Annotations are already embedded in the document bytes by
        // LatexAnnotationEngine. This just passes through, converting
        // the string back to UTF-8 bytes if needed.
        return document.DocumentBytes;
    }
}
```

This follows the same pattern as `PlaintextSerializer` — the annotation engine does the real work; the serializer is a pass-through.

## What NOT to Do

- Do NOT install pandoc as a NuGet package — there isn't one that works for .NET 10.0. Wrap it as a `Process` call.
- Do NOT attempt to build a full LaTeX parser — this is a multi-year project scope
- Do NOT change the 4 interface contracts — they're the pipeline's stable API
- Do NOT change `ReviewerOrchestrator` — it works with the interfaces regardless of format

## Conventions to Follow

- Namespace: `TheOrthogonizer.Providers.Latex`
- All classes: `sealed class` implementing the appropriate interface
- All dependencies: constructor injection (though the LaTeX providers mainly use built-in types)
- Use `[GeneratedRegex]` partial methods for regex patterns (matching `PlaintextDocumentParser`)
- Use `Task.FromResult` for synchronous implementations
- Use C# 14 collection expressions `[]`
- Follow `PlaintextDocumentParser` patterns as closely as possible

## DI Registration Changes (Program.cs)

When LaTeX providers exist, you need format-aware DI. Currently, DI registers one implementation per interface:

```csharp
services.AddSingleton<IDocumentParser, PlaintextDocumentParser>();
```

For multi-format support, either:
1. Register format-specific services and resolve via a factory based on `DocumentInput.Format`
2. Use keyed DI (`services.AddKeyedSingleton<>`)
3. Create a `DocumentParserFactory` that returns the correct parser

For v1, the simplest approach: **switch DI registration based on config**:

```csharp
if (config.DocumentProvider == "latex")
{
    services.AddSingleton<IDocumentParser, LatexDocumentParser>();
    services.AddSingleton<ISectionSegmenter, PlaintextSectionSegmenter>(); // reuse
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
```

## Verification

Test with a simple LaTeX paper:

```latex
\documentclass{article}
\title{Sample Paper}
\author{A. Researcher}
\begin{document}
\begin{abstract}
This paper presents a novel approach to neural network pruning.
\end{abstract}

\section{Introduction}
Deep learning models have grown significantly in size \cite{vaswani2017attention}.

\section{Methodology}
We propose a gradient-based pruning method.

\section{Results}
Our method achieves 90\% sparsity.

\section{Conclusion}
We have shown effective compression \cite{he2016deep}.
\end{document}
```

Save as `test.tex` and run through the pipeline. Expected: pandoc converts to plain text, sections are parsed, citations `vaswani2017attention` and `he2016deep` are extracted, and annotations are inserted as `% REVIEW:` comments in the output.

```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

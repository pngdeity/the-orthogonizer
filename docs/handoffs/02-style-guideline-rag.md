# Handoff: Style Guideline RAG

## Status

`IStyleGuidelineRepository` is stubbed in `Program.cs:128-162` as `StubStyleGuidelineRepository`. It returns 1 hardcoded entry for every query. The Style Reviewer agent calls `search_style_guideline` and `get_style_guideline_entry` AIFunctions to validate formatting, but gets no useful results. This handoff covers implementing a real style guideline repository.

## Prerequisites for the AI Agent

Read these before writing any code:
- `docs/ARCHITECTURE.md` — especially the Style Reviewer agent section and data flow
- `docs/AGENTS.md` — build commands, conventions, library docs
- `src/TheOrthogonizer/Interfaces/IStyleGuidelineRepository.cs` — the 3-method interface
- `src/TheOrthogonizer/Models/StyleGuidelineModels.cs` — `StyleGuidelineEntry`, `JournalStyleConfig`, `CitationFormat`
- `src/TheOrthogonizer/Tools/StyleGuidelineSearchTool.cs` — how AIFunctions call the repository
- `src/TheOrthogonizer/Prompts/StyleReviewerPrompts.cs` — system prompt and batch formatter
- `src/TheOrthogonizer/Program.cs:28-31` — how `JournalStyleConfig` and the stub are registered

## Interface Contract

```csharp
public interface IStyleGuidelineRepository
{
    // Semantic search over guideline entries
    Task<List<StyleGuidelineEntry>> SearchAsync(
        string query, int topK = 5, CancellationToken ct = default);

    // Get a specific entry by ID
    Task<StyleGuidelineEntry?> GetEntryAsync(
        string entryId, CancellationToken ct = default);

    // Get the structured journal config for a journal ID
    Task<JournalStyleConfig> GetJournalConfigAsync(
        string journalId, CancellationToken ct = default);
}
```

`StyleGuidelineEntry` fields:
- `EntryId` — unique string ID
- `Category` — e.g. "Formatting", "Citation", "Headings"
- `Rule` — the guideline text (what gets searched/embedded)
- `Example` — correct usage example
- `CounterExample` — incorrect usage example
- `EmbeddingScore` — optional float, set by search for ranking

## Implementation Options

### Option A: Keyword Search (BM25 via Lucene.NET — good v1)

**NuGet packages:**
```xml
<PackageReference Include="Lucene.Net" Version="4.8.0-beta00016" />
<PackageReference Include="Lucene.Net.Analysis.Common" Version="4.8.0-beta00016" />
```

**Pros:** No external services, no embedding model, works offline, good for exact matches.
**Cons:** Poor on synonyms ("section heading format" won't match "title case capitalization").
**Effort:** ~2 hours.

**Implementation sketch:**
```csharp
namespace TheOrthogonizer.Providers.StyleGuidelines;

public sealed class LuceneStyleGuidelineRepository : IStyleGuidelineRepository
{
    private readonly RAMDirectory _indexDirectory = new();
    private readonly StandardAnalyzer _analyzer = new(LuceneVersion.LUCENE_48);
    private readonly Dictionary<string, StyleGuidelineEntry> _entries = new();
    private readonly JournalStyleConfig _journalConfig;

    public LuceneStyleGuidelineRepository(
        IEnumerable<StyleGuidelineEntry> entries,
        JournalStyleConfig journalConfig)
    {
        _journalConfig = journalConfig;
        var config = new IndexWriterConfig(LuceneVersion.LUCENE_48, _analyzer);
        using var writer = new IndexWriter(_indexDirectory, config);
        foreach (var entry in entries)
        {
            _entries[entry.EntryId] = entry;
            var doc = new Document
            {
                new StringField("entryId", entry.EntryId, Field.Store.YES),
                new TextField("rule", entry.Rule, Field.Store.YES),
                new TextField("category", entry.Category, Field.Store.YES)
            };
            writer.AddDocument(doc);
        }
        writer.Commit();
    }

    public Task<List<StyleGuidelineEntry>> SearchAsync(
        string query, int topK = 5, CancellationToken ct = default)
    {
        using var reader = DirectoryReader.Open(_indexDirectory);
        var searcher = new IndexSearcher(reader);
        var parser = new MultiFieldQueryParser(
            LuceneVersion.LUCENE_48, new[] { "rule", "category" }, _analyzer);
        var hits = searcher.Search(parser.Parse(query), topK);
        var results = hits.ScoreDocs.Select(hit =>
        {
            var doc = searcher.Doc(hit.Doc);
            var entry = _entries[doc.Get("entryId")];
            return entry with { EmbeddingScore = hit.Score };
        }).ToList();
        return Task.FromResult(results);
    }

    public Task<StyleGuidelineEntry?> GetEntryAsync(
        string entryId, CancellationToken ct = default)
    {
        _entries.TryGetValue(entryId, out var entry);
        return Task.FromResult(entry);
    }

    public Task<JournalStyleConfig> GetJournalConfigAsync(
        string journalId, CancellationToken ct = default)
        => Task.FromResult(_journalConfig);
}
```

Register as singleton in DI, seed with all guideline entries at construction.

### Option B: In-Memory Embeddings + Cosine Similarity (best quality)

**NuGet package:** `System.Numerics.Tensors` (already transitive via `Microsoft.Extensions.AI`).

Plus an embedding model — see below.

**Embedding providers:**

| Provider | NuGet | Model | Dimension | Offline? |
|---|---|---|---|---|
| Ollama (local) | `OllamaSharp` 5.4.25 | `nomic-embed-text` | 768d | Yes |
| OpenAI | Already transitive | `text-embedding-3-small` | 1536d | No |
| ONNX | `Microsoft.ML.OnnxRuntime` | `all-MiniLM-L6-v2` | 384d | Yes |

**Implementation approach:**
1. At construction, embed all guideline `Rule` texts via `IEmbeddingGenerator<string, Embedding<float>>`
2. Store entries + embeddings in `ConcurrentDictionary`
3. On search, embed the query, compute cosine similarity via `TensorPrimitives.CosineSimilarity()`, return top-K
4. Set `EmbeddingScore` to the similarity value

**Ollama setup for embeddings (fully offline):**
```bash
ollama pull nomic-embed-text
```
Then `OllamaApiClient` implements `IEmbeddingGenerator<string, Embedding<float>>`.

**Pros:** Catches semantic equivalents ("section heading format" ↔ "title case for sections"). Fully offline with Ollama.
**Cons:** Requires seed data, embedding model setup.
**Effort:** ~4 hours with Ollama.

### Option C: Embedded JSON Resource + Simple Contains (quickest, lowest quality)

No NuGet packages. Embed JSON guideline data as an embedded resource, use `string.Contains` / `StartsWith` for keyword matching.

**Pros:** Zero dependencies, immediate.
**Cons:** Poor quality — no ranking, no semantic matching.
**Effort:** ~1 hour.

## Guideline Data

You need ~50-200 guideline entries for each journal. Here's an example seed for IEEE:

```csharp
public static class IEEEGuidelines
{
    public static List<StyleGuidelineEntry> All() => new()
    {
        new() { EntryId = "ieee-h1", Category = "Headings",
            Rule = "Section headings must use Title Case capitalization.",
            Example = "Methodology and Experimental Setup",
            CounterExample = "methodology and experimental setup" },
        new() { EntryId = "ieee-h2", Category = "Headings",
            Rule = "Primary section headings must be centered, bold, 10pt.",
            Example = "I. INTRODUCTION", CounterExample = null },
        new() { EntryId = "ieee-h3", Category = "Headings",
            Rule = "Subsection headings must be italic, left-aligned.",
            Example = "A. Data Collection", CounterExample = null },
        new() { EntryId = "ieee-c1", Category = "Citation",
            Rule = "Citations must use IEEE numeric format: [1], [2], [3].",
            Example = "As shown in [1] and [2]", CounterExample = "As shown in (Smith, 2020)" },
        new() { EntryId = "ieee-c2", Category = "Citation",
            Rule = "Citations must be numbered in order of appearance.",
            Example = "First citation [1], second [2]", CounterExample = null },
        new() { EntryId = "ieee-f1", Category = "Formatting",
            Rule = "Abstract must be limited to 200 words.",
            Example = null, CounterExample = null },
        new() { EntryId = "ieee-f2", Category = "Formatting",
            Rule = "Figures and tables must be centered with captions below.",
            Example = "Fig. 1. System architecture.", CounterExample = null },
        new() { EntryId = "ieee-s1", Category = "Structure",
            Rule = "Papers must include: Abstract, Introduction, Methodology, Results, Discussion, Conclusion, References.",
            Example = null, CounterExample = null },
        // ... more entries for page limits, equation formatting, author bios, keywords, etc.
    };
}
```

Create similar classes for ACM, APA, etc. as `JournalPresets` are expanded.

## What to Implement

### 1. Create `src/TheOrthogonizer/Providers/StyleGuidelines/EmbeddedStyleGuidelineRepository.cs`

Implement one of the options above. Recommendation for v1: **Option A (Lucene.NET keyword search)** — it's robust for guideline-style queries (which are keywordy by nature), requires no embedding model, and works offline.

Alternatively, implement **Option B** if you want best quality.

### 2. Create guideline data files

Create `src/TheOrthogonizer/Providers/StyleGuidelines/Data/` with one file per journal:
- `IEEEGuidelines.cs` — `public static List<StyleGuidelineEntry> All()`
- `ACMGuidelines.cs` — same pattern
- `APAGuidelines.cs` — same pattern

### 3. Update `Program.cs` DI Registration

Replace the stub registration (lines 30-31):
```csharp
services.AddSingleton<IStyleGuidelineRepository>(
    _ => new StubStyleGuidelineRepository(journalConfig));
```

With the real implementation:
```csharp
var guidelines = IEEEGuidelines.All(); // or select based on journal
services.AddSingleton<IStyleGuidelineRepository>(
    _ => new EmbeddedStyleGuidelineRepository(guidelines, journalConfig));
```

If you implement a multi-journal repository, pass all guideline sets and select based on journal ID in `GetJournalConfigAsync`.

### 4. Update `JournalPresets` if needed

The existing `JournalPresets.IEEE()` in `Program.cs:180-200` provides the `JournalStyleConfig`. Add `ACM()` and `APA()` presets following the same pattern.

## What NOT to Do

- Do NOT change `IStyleGuidelineRepository` interface — it's the contract that `StyleGuidelineSearchTool` and the Style Reviewer agent depend on
- Do NOT change `StyleGuidelineSearchTool.cs` — it wraps the interface correctly
- Do NOT change the Style Reviewer prompt in `StyleReviewerPrompts.cs` unless you also change the expected output format
- Do NOT use `EmbeddingScore` for anything other than ranking in the search results

## Conventions to Follow

- Namespace: `TheOrthogonizer.Providers.StyleGuidelines`
- Class: `sealed class` with constructor injection
- All dependencies passed via constructor
- Use `Task.FromResult` for synchronous implementations
- Use C# 14 collection expressions `[]` for list initialization
- Use `required` and `{ get; init; }` for model properties

## Verification

After implementation, run the demo. The Style Reviewer agent should call `search_style_guideline` and receive relevant guideline entries. The quality depends on the guideline data you provide — cover the most common IEEE/ACM formatting rules thoroughly.

```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

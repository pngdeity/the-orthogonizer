namespace TheOrthogonizer.Models;

public sealed record StyleGuidelineEntry
{
    public required string EntryId { get; init; }
    public required string Category { get; init; }
    public required string Rule { get; init; }
    public string? Example { get; init; }
    public string? CounterExample { get; init; }
    public float? EmbeddingScore { get; init; }
}

public sealed record JournalStyleConfig
{
    public required string JournalId { get; init; }
    public required string JournalName { get; init; }
    public required CitationFormat CitationFormat { get; init; }
    public int MaxPages { get; init; }
    public int MaxWords { get; init; }
    public SectionType[] RequiredSections { get; init; } = [];
    public string[] RequiredStatements { get; init; } = [];
}

public enum CitationFormat { IEEE, APA, MLA, Chicago, ACM, Vancouver }

public sealed record ReferenceValidationResult
{
    public required string CitationId { get; init; }
    public bool Exists { get; init; }
    public string? Doi { get; init; }
    public string? Title { get; init; }
    public string? Error { get; init; }
}

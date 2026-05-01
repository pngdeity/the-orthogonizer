namespace TheOrthogonizer.Models;

public sealed record DocumentInput
{
    public required byte[] Content { get; init; }
    public required string Filename { get; init; }
    public required string DocumentId { get; init; }
    public required DocumentFormat Format { get; init; }
    public DocumentMetadata? Metadata { get; init; }
}

public enum DocumentFormat { Latex, PlainText, Docx }

public sealed record DocumentMetadata
{
    public string? Title { get; init; }
    public string[] Authors { get; init; } = [];
    public string? JournalId { get; init; }
    public DateTime? SubmittedAt { get; init; }
}

public sealed record AcademicDocument
{
    public required string DocumentId { get; init; }
    public required string FullText { get; init; }
    public List<DocumentSection> RawSections { get; init; } = [];
    public List<Figure> Figures { get; init; } = [];
    public List<TableModel> Tables { get; init; } = [];
    public List<CitationRef> Citations { get; init; } = [];
}

public sealed record DocumentSection
{
    public required string Id { get; init; }
    public int Ordinal { get; init; }
    public string? Heading { get; init; }
    public List<Paragraph> Paragraphs { get; init; } = [];
}

public sealed record Paragraph
{
    public required string Id { get; init; }
    public required string Text { get; init; }
    public int IndexInSection { get; init; }
}

public sealed record Figure
{
    public required string Id { get; init; }
    public string? Caption { get; init; }
    public int SectionIndex { get; init; }
    public string? ImagePath { get; init; }
}

public sealed record TableModel
{
    public required string Id { get; init; }
    public string? Caption { get; init; }
    public int SectionIndex { get; init; }
    public int RowCount { get; init; }
    public int ColumnCount { get; init; }
    public List<List<string>> Cells { get; init; } = [];
}

public sealed record CitationRef
{
    public required string Id { get; init; }
    public required string RawText { get; init; }
    public int SectionIndex { get; init; }
    public int ParagraphIndex { get; init; }
}

public sealed record Section
{
    public required string SectionId { get; init; }
    public required SectionType Type { get; init; }
    public required string Text { get; init; }
    public string? Heading { get; init; }
    public int Ordinal { get; init; }
    public int StartCharOffset { get; init; }
    public int EndCharOffset { get; init; }
}

public enum SectionType
{
    Title,
    Abstract,
    Keywords,
    Introduction,
    RelatedWork,
    Methodology,
    Results,
    Discussion,
    Conclusion,
    Acknowledgments,
    References,
    Appendix,
    Unknown
}

public sealed record SectionBatch
{
    public required string BatchId { get; init; }
    public required string DocumentId { get; init; }
    public required List<Section> Sections { get; init; }
    public int BatchIndex { get; init; }
    public int TotalBatches { get; init; }
}

public sealed record SynthesisInput
{
    public required List<StyleReviewFinding> StyleFindings { get; init; }
    public required List<TechnicalReviewFinding> TechnicalFindings { get; init; }
    public required List<ReferenceReviewFinding> ReferenceFindings { get; init; }
}

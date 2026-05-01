namespace TheOrthogonizer.Models;

public sealed record AnnotatedDocument
{
    public required byte[] DocumentBytes { get; init; }
    public required string DocumentId { get; init; }
    public required List<Annotation> Annotations { get; init; }
    public DateTime AppliedAt { get; init; }
}

public sealed record Annotation
{
    public required string AnnotationId { get; init; }
    public required string SectionId { get; init; }
    public required AnnotationType Type { get; init; }
    public required string Text { get; init; }
    public string? FeedbackSourceId { get; init; }
    public bool WasApprovedByHuman { get; init; }
}

public enum AnnotationType { MarginalComment, InlineCorrection }

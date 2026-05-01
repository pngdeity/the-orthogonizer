namespace TheOrthogonizer.Models;

public sealed record FeedbackPlan
{
    public required string DocumentId { get; init; }
    public required List<FeedbackItem> Findings { get; init; }
    public FeedbackSummary Summary { get; init; } = new();
    public List<ConflictResolution> ResolvedConflicts { get; init; } = [];
}

public sealed record FeedbackItem
{
    public required string FeedbackId { get; init; }
    public int Priority { get; init; }
    public required string SectionId { get; init; }
    public required FeedbackType Type { get; init; }
    public required FindingSeverity Severity { get; init; }
    public required string Description { get; init; }
    public string? SuggestedFix { get; init; }
    public string? AffectedText { get; init; }
    public required FeedbackOrigin Origin { get; init; }
    public string[] SourceIds { get; init; } = [];
    public bool IsApproved { get; set; }
}

public enum FeedbackType { Correction, Suggestion, Question, Observation }

public enum FeedbackOrigin { StyleReview, TechnicalReview, ReferenceReview, Multiple }

public sealed record FeedbackSummary
{
    public int TotalFindings { get; init; }
    public int CriticalFindings { get; init; }
    public int MajorFindings { get; init; }
    public Dictionary<string, int> FindingsByCategory { get; init; } = [];
    public string ExecutiveSummary { get; init; } = "";
}

public sealed record ConflictResolution
{
    public required string ConflictId { get; init; }
    public required string FeedbackIdA { get; init; }
    public required string FeedbackIdB { get; init; }
    public required string Resolution { get; init; }
    public required string Rationale { get; init; }
}

public sealed record ReviewRequest
{
    public required FeedbackPlan FeedbackPlan { get; init; }
    public required string Instructions { get; init; }
}

namespace TheOrthogonizer.Models;

public sealed record StyleReviewFinding
{
    public required string FindingId { get; init; }
    public required string SectionId { get; init; }
    public required string GuidelineEntryId { get; init; }
    public required FindingSeverity Severity { get; init; }
    public required string Description { get; init; }
    public string? SuggestedFix { get; init; }
    public string? AffectedText { get; init; }
}

public sealed record TechnicalReviewFinding
{
    public required string FindingId { get; init; }
    public required string SectionId { get; init; }
    public required TechnicalCategory Category { get; init; }
    public required FindingSeverity Severity { get; init; }
    public required string Description { get; init; }
    public string? SuggestedFix { get; init; }
    public string? AffectedText { get; init; }
}

public enum TechnicalCategory
{
    Methodology,
    StatisticalValidity,
    Reproducibility,
    LogicalCoherence,
    Novelty,
    Clarity,
    EthicalCompliance
}

public sealed record ReferenceReviewFinding
{
    public required string FindingId { get; init; }
    public required string CitationId { get; init; }
    public required FindingSeverity Severity { get; init; }
    public required string Description { get; init; }
    public string? SuggestedFix { get; init; }
    public bool IsVerified { get; init; }
}

public enum FindingSeverity
{
    Critical,
    Major,
    Minor,
    Suggestion
}

public static class SeverityOrder
{
    private static readonly Dictionary<FindingSeverity, int> Order =
        new()
        {
            [FindingSeverity.Critical] = 0,
            [FindingSeverity.Major] = 1,
            [FindingSeverity.Minor] = 2,
            [FindingSeverity.Suggestion] = 3,
        };

    public static bool IsAtLeast(this FindingSeverity severity, FindingSeverity threshold)
    {
        return Order[severity] <= Order[threshold];
    }

    public static bool IsBelow(this FindingSeverity severity, FindingSeverity threshold)
    {
        return Order[severity] > Order[threshold];
    }
}

using TheOrthogonizer.Models;

namespace TheOrthogonizer;

public sealed record ReviewerConfig
{
    public long MaxDocumentSizeBytes { get; init; } = 50 * 1024 * 1024;
    public DocumentFormat[] SupportedFormats { get; init; } = [DocumentFormat.Latex, DocumentFormat.PlainText];

    public int MaxTokensPerLlmBatch { get; init; } = 8000;

    public string StyleReviewerModel { get; init; } = "gpt-4o";
    public string TechnicalReviewerModel { get; init; } = "gpt-4o";
    public string ReferenceReviewerModel { get; init; } = "gpt-4o";
    public string SynthesisModel { get; init; } = "gpt-4o";
    public float Temperature { get; init; } = 0.1f;
    public int MaxCompletionTokens { get; init; } = 4096;

    public string DefaultJournalId { get; init; } = "default";

    public FindingSeverity AutoApproveBelowSeverity { get; init; } = FindingSeverity.Minor;

    public bool EnablePiiRedaction { get; init; } = true;

    public string DocumentProvider { get; init; } = "plaintext";

    public int ExecutorTimeoutSeconds { get; init; } = 300;
    public int? HumanReviewTimeoutSeconds { get; init; } = null;
}

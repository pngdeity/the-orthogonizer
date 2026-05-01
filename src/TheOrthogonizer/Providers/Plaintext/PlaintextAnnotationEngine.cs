using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Plaintext;

public sealed class PlaintextAnnotationEngine : IAnnotationEngine
{
    public Task<AnnotatedDocument> ApplyAnnotationsAsync(
        AcademicDocument document,
        FeedbackPlan plan,
        CancellationToken ct = default)
    {
        var text = document.FullText;
        var annotations = new List<Annotation>();

        foreach (var finding in plan.Findings
            .Where(f => f.IsApproved)
            .OrderBy(f => f.Priority))
        {
            var annotation = new Annotation
            {
                AnnotationId = $"ann_{finding.FeedbackId}",
                SectionId = finding.SectionId,
                Type = finding switch
                {
                    { Type: FeedbackType.Correction } => AnnotationType.InlineCorrection,
                    _ => AnnotationType.MarginalComment
                },
                Text = FormatAnnotation(finding),
                FeedbackSourceId = finding.FeedbackId,
                WasApprovedByHuman = true
            };

            annotations.Add(annotation);

            text = finding.Type switch
            {
                FeedbackType.Correction when finding.SuggestedFix != null
                    => text.Replace(
                        finding.AffectedText ?? "",
                        $"[{finding.AffectedText} → {finding.SuggestedFix}]"),
                FeedbackType.Suggestion
                    => AppendAnnotation(text, annotation),
                FeedbackType.Question
                    => AppendAnnotation(text, annotation),
                _ => AppendAnnotation(text, annotation)
            };
        }

        var result = new AnnotatedDocument
        {
            DocumentBytes = System.Text.Encoding.UTF8.GetBytes(text),
            DocumentId = plan.DocumentId,
            Annotations = annotations,
            AppliedAt = DateTime.UtcNow
        };

        return Task.FromResult(result);
    }

    private static string FormatAnnotation(FeedbackItem finding)
    {
        return $"[{finding.Severity}] [{finding.Origin}] {finding.Description}"
               + (finding.SuggestedFix != null ? $" — Fix: {finding.SuggestedFix}" : "");
    }

    private static string AppendAnnotation(string text, Annotation annotation)
    {
        return text + $"\n\n[ANNOTATION {annotation.AnnotationId}]: {annotation.Text}";
    }
}

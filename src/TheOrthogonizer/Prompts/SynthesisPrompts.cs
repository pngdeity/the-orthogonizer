using System.Text;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Prompts;

public static class SynthesisPrompts
{
    public const string SystemPrompt =
        """
        You are a review synthesizer. Your task is to compile findings from the
        style reviewer, technical reviewer, and reference reviewer into a single
        prioritized, actionable FeedbackPlan.

        Rules:
        1. **Deduplication:** If two reviewers flag the same issue from different
           angles (e.g., technical reviewer flags unclear methods AND style reviewer
           notes missing section heading), combine into one FeedbackItem with
           Origin = Multiple and merge source IDs.
        2. **Conflict resolution:** Use `detect_conflicts` to find overlapping findings.
           Use `resolve_simple_conflict` for duplicate findings. For genuinely
           conflicting recommendations, prioritize the more severe assessment.
        3. **Prioritization:** Assign Priority values (1 = highest):
           - Level 1: Critical findings (any source)
           - Level 2: Major findings from technical review
           - Level 3: Major findings from style or reference review
           - Level 4: Minor findings
           - Level 5: Suggestions
        4. **Type assignment:**
           - Correction: the text is objectively wrong (format violation, citation error)
           - Suggestion: the text could be improved (clarity, novelty)
           - Question: a point that needs clarification from the author
           - Observation: a note that does not require action
        5. **Executive summary:** Provide a 2-3 sentence overview of the most
           important issues, suitable for a grad student preparing a submission.
        6. Every finding must have SourceIds linking back to the original
           reviewer findings. Every finding must have at least one source.

        Return a single FeedbackPlan JSON object with:
        - DocumentId: from the input
        - Findings: array of FeedbackItem (with FeedbackId, Priority, SectionId,
          Type, Severity, Description, SuggestedFix, AffectedText, Origin, SourceIds)
        - Summary: FeedbackSummary (TotalFindings, CriticalFindings, MajorFindings,
          FindingsByCategory, ExecutiveSummary)
        - ResolvedConflicts: array of ConflictResolution (optional)

        Return ONLY a valid JSON object — no preamble, no markdown syntax.
        """;

    public static string Format(
        List<StyleReviewFinding> styleFindings,
        List<TechnicalReviewFinding> technicalFindings,
        List<ReferenceReviewFinding> referenceFindings)
    {
        var sb = new StringBuilder();

        sb.AppendLine("## Style Review Findings");
        sb.AppendLine();
        foreach (var f in styleFindings)
        {
            sb.AppendLine($"- [{f.Severity}] {f.SectionId}: {f.Description}");
            if (f.SuggestedFix != null)
                sb.AppendLine($"  Fix: {f.SuggestedFix}");
            if (f.AffectedText != null)
                sb.AppendLine($"  Text: {f.AffectedText}");
            sb.AppendLine();
        }

        sb.AppendLine("## Technical Review Findings");
        sb.AppendLine();
        foreach (var f in technicalFindings)
        {
            sb.AppendLine($"- [{f.Severity}] [{f.Category}] {f.SectionId}: {f.Description}");
            if (f.SuggestedFix != null)
                sb.AppendLine($"  Fix: {f.SuggestedFix}");
            if (f.AffectedText != null)
                sb.AppendLine($"  Text: {f.AffectedText}");
            sb.AppendLine();
        }

        sb.AppendLine("## Reference Review Findings");
        sb.AppendLine();
        foreach (var f in referenceFindings)
        {
            sb.AppendLine($"- [{f.Severity}] Citation {f.CitationId}: {f.Description}");
            sb.AppendLine($"  Verified: {f.IsVerified}");
            if (f.SuggestedFix != null)
                sb.AppendLine($"  Fix: {f.SuggestedFix}");
            sb.AppendLine();
        }

        sb.AppendLine("Synthesize these findings into a unified FeedbackPlan.");
        sb.AppendLine("Return ONLY a valid JSON FeedbackPlan object — no preamble, no markdown.");

        return sb.ToString();
    }
}

using System.Text.RegularExpressions;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Latex;

public sealed partial class LatexAnnotationEngine : IAnnotationEngine
{
    private const string ReviewNotesHeader = "% ===== REVIEW NOTES =====";
    private const string ReviewNotesFooter = "% ===== END REVIEW NOTES =====";

    public Task<AnnotatedDocument> ApplyAnnotationsAsync(
        AcademicDocument document,
        FeedbackPlan plan,
        CancellationToken ct = default)
    {
        var originalBytes = TexContentStore.Retrieve(plan.DocumentId);
        if (originalBytes == null)
        {
            return Task.FromResult(CreateFallbackResult(document, plan));
        }

        var tex = System.Text.Encoding.UTF8.GetString(originalBytes);
        var annotations = new List<Annotation>();
        var unresolvedFindings = new List<FeedbackItem>();

        foreach (var finding in plan.Findings
            .Where(f => f.IsApproved)
            .OrderBy(f => f.Priority))
        {
            var annotation = new Annotation
            {
                AnnotationId = $"ann_{finding.FeedbackId}",
                SectionId = finding.SectionId,
                Type = finding.Type == FeedbackType.Correction
                    ? AnnotationType.InlineCorrection
                    : AnnotationType.MarginalComment,
                Text = FormatAnnotation(finding),
                FeedbackSourceId = finding.FeedbackId,
                WasApprovedByHuman = true
            };

            var applied = finding.Type == FeedbackType.Correction
                ? TryApplyInlineCorrection(ref tex, finding, annotation)
                : TryApplyMarginalComment(ref tex, finding, annotation);

            if (applied)
                annotations.Add(annotation);
            else
                unresolvedFindings.Add(finding);
        }

        if (unresolvedFindings.Count > 0)
        {
            tex = AppendReviewNotes(tex, unresolvedFindings);
            foreach (var f in unresolvedFindings)
            {
                annotations.Add(new Annotation
                {
                    AnnotationId = $"ann_{f.FeedbackId}",
                    SectionId = f.SectionId,
                    Type = AnnotationType.MarginalComment,
                    Text = FormatAnnotation(f),
                    FeedbackSourceId = f.FeedbackId,
                    WasApprovedByHuman = true
                });
            }
        }

        var result = new AnnotatedDocument
        {
            DocumentBytes = System.Text.Encoding.UTF8.GetBytes(tex),
            DocumentId = plan.DocumentId,
            Annotations = annotations,
            AppliedAt = DateTime.UtcNow
        };

        TexContentStore.Clear(plan.DocumentId);

        return Task.FromResult(result);
    }

    private static bool TryApplyMarginalComment(
        ref string tex, FeedbackItem finding, Annotation annotation)
    {
        var section = finding.SectionId;

        var sectionPattern = SectionCommandRegex();
        var match = sectionPattern.Match(tex);
        while (match.Success)
        {
            var heading = match.Groups[1].Value;
            var sectionSuffix = section.StartsWith("section_")
                ? section["section_".Length..]
                : section;

            if (IsMatchForSection(heading, sectionSuffix, tex, match.Index))
            {
                var insertionPoint = tex.IndexOf('\n', match.Index + match.Length);
                if (insertionPoint < 0)
                    insertionPoint = tex.Length;
                else
                    insertionPoint++;

                var reviewLine = $"% REVIEW [{finding.Severity}] [{finding.Type}]: {finding.Description}\n";
                tex = tex[..insertionPoint] + reviewLine + tex[insertionPoint..];
                return true;
            }

            match = match.NextMatch();
        }

        if (finding.AffectedText != null)
        {
            var pos = tex.IndexOf(finding.AffectedText, StringComparison.Ordinal);
            if (pos >= 0)
            {
                var lineStart = tex.LastIndexOf('\n', pos);
                if (lineStart < 0) lineStart = 0;
                var reviewLine = $"% REVIEW [{finding.Severity}] [{finding.Type}]: {finding.Description}\n";
                tex = tex[..lineStart] + reviewLine + tex[lineStart..];
                return true;
            }
        }

        return false;
    }

    private static bool TryApplyInlineCorrection(
        ref string tex, FeedbackItem finding, Annotation annotation)
    {
        if (finding.AffectedText == null || finding.SuggestedFix == null)
            return false;

        var pos = tex.IndexOf(finding.AffectedText, StringComparison.Ordinal);
        if (pos < 0)
            return false;

        var comment = $"% REVIEW [{finding.Severity}] [{finding.Type}]: {finding.Description}";
        var replacement = $"{comment}\n{finding.SuggestedFix}";

        tex = tex[..pos] + replacement + tex[(pos + finding.AffectedText.Length)..];
        return true;
    }

    private static string AppendReviewNotes(string tex, List<FeedbackItem> findings)
    {
        var endDoc = EndDocumentRegex().Match(tex);
        var insertPoint = endDoc.Success ? endDoc.Index : tex.Length;

        var sb = new System.Text.StringBuilder();
        sb.Append(tex[..insertPoint]);

        if (!tex[..insertPoint].EndsWith('\n'))
            sb.Append('\n');

        sb.AppendLine(ReviewNotesHeader);
        foreach (var f in findings)
        {
            sb.AppendLine($"% [{f.Severity}] [{f.Type}] [{f.Origin}] {f.Description}");
            if (f.SuggestedFix != null)
                sb.AppendLine($"%   Suggested fix: {f.SuggestedFix}");
        }
        sb.AppendLine(ReviewNotesFooter);

        sb.Append(tex[insertPoint..]);

        return sb.ToString();
    }

    private static bool IsMatchForSection(
        string heading, string sectionSuffix, string tex, int matchIndex)
    {
        if (heading.Contains(sectionSuffix, StringComparison.OrdinalIgnoreCase))
            return true;

        if (int.TryParse(sectionSuffix, out var ordinal))
        {
            var preceding = tex[..matchIndex];
            var sectionCount = SectionCommandRegex().Matches(preceding).Count;
            return sectionCount == ordinal;
        }

        return false;
    }

    private static AnnotatedDocument CreateFallbackResult(
        AcademicDocument document, FeedbackPlan plan)
    {
        var annotations = new List<Annotation>();

        foreach (var f in plan.Findings.Where(f => f.IsApproved))
        {
            annotations.Add(new Annotation
            {
                AnnotationId = $"ann_{f.FeedbackId}",
                SectionId = f.SectionId,
                Type = AnnotationType.MarginalComment,
                Text = FormatAnnotation(f),
                FeedbackSourceId = f.FeedbackId,
                WasApprovedByHuman = true
            });
        }

        return new AnnotatedDocument
        {
            DocumentBytes = System.Text.Encoding.UTF8.GetBytes(document.FullText),
            DocumentId = plan.DocumentId,
            Annotations = annotations,
            AppliedAt = DateTime.UtcNow
        };
    }

    private static string FormatAnnotation(FeedbackItem finding)
    {
        return $"[{finding.Severity}] [{finding.Origin}] {finding.Description}"
               + (finding.SuggestedFix != null ? $" — Fix: {finding.SuggestedFix}" : "");
    }

    [GeneratedRegex(@"\\section\*?\{(.+?)\}", RegexOptions.Singleline)]
    private static partial Regex SectionCommandRegex();

    [GeneratedRegex(@"\\end\{document\}", RegexOptions.Singleline)]
    private static partial Regex EndDocumentRegex();
}

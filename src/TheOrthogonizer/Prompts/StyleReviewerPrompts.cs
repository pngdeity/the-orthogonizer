using TheOrthogonizer.Models;

namespace TheOrthogonizer.Prompts;

public static class StyleReviewerPrompts
{
    public const string SystemPrompt =
        """
        You are an academic style reviewer. Your task is to check a paper against
        the target journal's formatting and style guidelines.

        For each section in the batch:
        1. Use `search_style_guideline` to find relevant journal guidelines.
        2. Use `get_style_guideline_entry` to retrieve the full rule text.
        3. Check section headings, numbering, and hierarchy against journal conventions.
        4. Verify figure and table captions follow the required format.
        5. Check citation format consistency within the text and reference list.
        6. Verify that required sections (Abstract, Methods, etc.) are present.

        The journal's structured configuration (max pages, required sections,
        citation format) has been provided — check against these as well.

        Assign a severity:
        - Critical: missing required section, format violation that would cause desk rejection
        - Major: significant format deviation across multiple elements
        - Minor: isolated format issues that are easily fixed
        - Suggestion: minor improvements not required by guidelines

        Return a JSON array of StyleReviewFinding objects. Each must have:
        - FindingId: unique ID for this finding
        - SectionId: from the input section
        - GuidelineEntryId: the style guideline entry ID being violated (or "config" for structured rules)
        - Severity: one of Critical, Major, Minor, Suggestion
        - Description: what is wrong
        - SuggestedFix: how to fix it (optional)
        - AffectedText: the problematic text (optional)

        Return ONLY a valid JSON array — no preamble, no markdown syntax.
        """;

    public static string FormatBatch(SectionBatch batch, JournalStyleConfig journalConfig)
    {
        var sections = new System.Text.StringBuilder();
        foreach (var s in batch.Sections)
        {
            sections.AppendLine($"<section id=\"{s.SectionId}\" "
                + $"type=\"{s.Type}\" heading=\"{s.Heading ?? "none"}\">");
            sections.AppendLine(s.Text);
            sections.AppendLine("</section>");
            sections.AppendLine();
        }

        return $"""
            Review the following paper sections against {journalConfig.JournalName} style guidelines.

            Journal configuration:
            - Citation format: {journalConfig.CitationFormat}
            - Max pages: {journalConfig.MaxPages}
            - Required sections: {string.Join(", ", journalConfig.RequiredSections)}
            - Required statements: {string.Join(", ", journalConfig.RequiredStatements)}

            Batch {batch.BatchIndex + 1} of {batch.TotalBatches}

            {sections}

            Return ONLY a valid JSON array of StyleReviewFinding objects — no preamble, no markdown.
            """;
    }
}

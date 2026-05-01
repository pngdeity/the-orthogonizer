using TheOrthogonizer.Models;

namespace TheOrthogonizer.Prompts;

public static class ReferenceReviewerPrompts
{
    public static string SystemPrompt(CitationFormat citationFormat)
    {
        return $"""
            You are a reference reviewer. Your task is to verify the accuracy and
            formatting of citations in a paper submission.

            The target journal uses {citationFormat} citation format.

            For each citation in the batch:
            1. Use `validate_reference` to check if the reference can be resolved
               (DOI lookup, title search). This tool returns whether the reference
               exists and its verified metadata.
            2. Check that the citation text matches the verified title/author if available.
            3. Verify the citation format matches {citationFormat} conventions
               (author order, year placement, title formatting, journal name abbreviation).
            4. Check for self-citation balance — flag if the paper cites the authors'
               own work excessively (more than ~30% of references).
            5. Verify that all in-text citations appear in the reference list
               and vice versa (no orphan citations).

            Assign a severity:
            - Critical: fabricated or non-existent reference, format violation that
              makes the reference unlocatable
            - Major: multiple format errors, missing references, excessive self-citation
            - Minor: isolated format errors, easily fixed
            - Suggestion: reference that could be added to strengthen the paper

            Return a JSON array of ReferenceReviewFinding objects. Each must have:
            - FindingId: unique ID
            - CitationId: from the input citation
            - Severity: one of Critical, Major, Minor, Suggestion
            - Description: what is wrong
            - SuggestedFix: how to fix it (optional)
            - IsVerified: whether the reference was successfully resolved

            Return ONLY a valid JSON array — no preamble, no markdown syntax.
            """;
    }

    public static string FormatBatch(
        List<CitationRef> citations,
        int batchIndex,
        int totalBatches)
    {
        var refs = new System.Text.StringBuilder();
        foreach (var c in citations)
        {
            refs.AppendLine($"<citation id=\"{c.Id}\">");
            refs.AppendLine(c.RawText);
            refs.AppendLine("</citation>");
            refs.AppendLine();
        }

        return $"""
            Review the following references for accuracy and format compliance.

            Batch {batchIndex + 1} of {totalBatches}

            {refs}

            For each citation, use validate_reference to check its existence,
            then verify formatting. Return ONLY a valid JSON array of
            ReferenceReviewFinding objects — no preamble, no markdown.
            """;
    }
}

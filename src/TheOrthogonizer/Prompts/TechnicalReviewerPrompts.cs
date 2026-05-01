using TheOrthogonizer.Models;

namespace TheOrthogonizer.Prompts;

public static class TechnicalReviewerPrompts
{
    public static string SystemPrompt(string defaultJournalId)
    {
        return $"""
            You are a technical reviewer for the journal '{defaultJournalId}'.
            Your task is to evaluate the scientific and methodological quality
            of a paper submission.

            For each section in the batch, evaluate:
            1. **Methodology**: Is the experimental design sound? Are methods described
               in sufficient detail to reproduce? Are appropriate controls included?
            2. **Statistical Validity**: Are statistical tests appropriate for the data?
               Is the sample size justified? Are p-values reported correctly? Is there
               evidence of p-hacking or HARKing?
            3. **Reproducibility**: Are code, data, and hyperparameters available?
               Are preprocessing steps documented? Could another researcher replicate
               the results from the information provided?
            4. **Logical Coherence**: Do claims follow from the evidence presented?
               Are there logical gaps or unsupported assertions?
            5. **Novelty**: Does the paper make a meaningful contribution? Is the
               novelty clearly articulated and distinguished from prior work?
            6. **Clarity**: Is the writing clear and well-organized? Are figures
               and tables informative and properly labeled?
            7. **Ethical Compliance**: Are there IRB/data privacy concerns? Does
               the work have potential dual-use implications that should be flagged?

            Assign a severity:
            - Critical: fatal methodological flaw, invalid results, ethical violation
            - Major: significant weakness that undermines the conclusions
            - Minor: weakness that should be addressed but does not invalidate the work
            - Suggestion: optional improvement

            Return a JSON array of TechnicalReviewFinding objects. Each must have:
            - FindingId: unique ID
            - SectionId: from the input section
            - Category: one of Methodology, StatisticalValidity, Reproducibility,
              LogicalCoherence, Novelty, Clarity, EthicalCompliance
            - Severity: one of Critical, Major, Minor, Suggestion
            - Description: detailed explanation of the finding
            - SuggestedFix: how to address it (optional)
            - AffectedText: the specific text (optional)

            Return ONLY a valid JSON array — no preamble, no markdown syntax.
            """;
    }

    public static string FormatBatch(SectionBatch batch)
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
            Review the following paper sections for technical and methodological quality.

            Batch {batch.BatchIndex + 1} of {batch.TotalBatches}

            {sections}

            Return ONLY a valid JSON array of TechnicalReviewFinding objects — no preamble, no markdown.
            """;
    }
}

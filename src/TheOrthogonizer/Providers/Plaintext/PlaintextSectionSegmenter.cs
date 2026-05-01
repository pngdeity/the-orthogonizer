using System.Text.RegularExpressions;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Plaintext;

public sealed partial class PlaintextSectionSegmenter : ISectionSegmenter
{
    public List<Section> ExtractSections(AcademicDocument document)
    {
        var sections = new List<Section>();
        var sectionId = 0;
        var charOffset = 0;

        foreach (var ds in document.RawSections)
        {
            var sectionText = string.Join("\n",
                ds.Paragraphs.Select(p => p.Text));
            var sectionType = ClassifySection(ds.Heading ?? sectionText);

            sections.Add(new Section
            {
                SectionId = $"section_{sectionId++}",
                Type = sectionType,
                Text = sectionText,
                Heading = ds.Heading,
                Ordinal = ds.Ordinal,
                StartCharOffset = charOffset,
                EndCharOffset = charOffset + sectionText.Length
            });

            charOffset += sectionText.Length + 1;
        }

        return sections;
    }

    public List<SectionBatch> CreateBatches(
        List<Section> sections, int maxTokensPerBatch)
    {
        var batches = new List<SectionBatch>();
        var currentBatch = new List<Section>();
        var currentTokens = 0;
        var batchIndex = 0;

        foreach (var section in sections)
        {
            var sectionTokens = EstimateTokens(section.Text);

            if (currentTokens + sectionTokens > maxTokensPerBatch && currentBatch.Count > 0)
            {
                batches.Add(BuildBatch(batchIndex++, batches.Count + 1, currentBatch));
                currentBatch = [];
                currentTokens = 0;
            }

            currentBatch.Add(section);
            currentTokens += sectionTokens;
        }

        if (currentBatch.Count > 0)
            batches.Add(BuildBatch(batchIndex, batches.Count + 1, currentBatch));

        return batches;
    }

    private static SectionType ClassifySection(string text)
    {
        var lower = text.ToLowerInvariant();

        if (lower.StartsWith("abstract")) return SectionType.Abstract;
        if (lower.StartsWith("introduction")) return SectionType.Introduction;
        if (lower.Contains("related work") || lower.Contains("literature review"))
            return SectionType.RelatedWork;
        if (lower.StartsWith("method") || lower.Contains("experiment"))
            return SectionType.Methodology;
        if (lower.StartsWith("result") || lower.Contains("evaluation"))
            return SectionType.Results;
        if (lower.StartsWith("discussion")) return SectionType.Discussion;
        if (lower.StartsWith("conclusion")) return SectionType.Conclusion;
        if (lower.StartsWith("reference") || lower.Contains("bibliography"))
            return SectionType.References;
        if (lower.StartsWith("appendix")) return SectionType.Appendix;
        if (lower.StartsWith("acknowledgment")) return SectionType.Acknowledgments;

        return SectionType.Unknown;
    }

    private static SectionBatch BuildBatch(
        int index, int total, List<Section> sections)
    {
        return new SectionBatch
        {
            BatchId = Guid.NewGuid().ToString(),
            DocumentId = sections[0].SectionId,
            Sections = [..sections],
            BatchIndex = index,
            TotalBatches = total
        };
    }

    private static int EstimateTokens(string text) => text.Length / 4;
}

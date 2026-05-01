using System.Text.RegularExpressions;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Plaintext;

public sealed partial class PlaintextDocumentParser : IDocumentParser
{
    public AcademicDocument Parse(byte[] content, string documentId)
    {
        var text = System.Text.Encoding.UTF8.GetString(content);
        var lines = text.Split('\n');

        var sections = new List<DocumentSection>();
        var paragraphs = new List<Paragraph>();
        var sectionOrdinal = 0;
        var paragraphIndex = 0;
        string? currentHeading = null;

        foreach (var line in lines)
        {
            if (SectionHeadingRegex().IsMatch(line) && paragraphs.Count > 0)
            {
                sections.Add(new DocumentSection
                {
                    Id = $"s{sectionOrdinal}",
                    Ordinal = sectionOrdinal,
                    Heading = currentHeading,
                    Paragraphs = paragraphs
                });
                sectionOrdinal++;
                paragraphs = [];
                paragraphIndex = 0;
            }

            var trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                if (SectionHeadingRegex().IsMatch(line))
                    currentHeading = trimmed;

                paragraphs.Add(new Paragraph
                {
                    Id = $"p{sectionOrdinal}_{paragraphIndex++}",
                    Text = trimmed,
                    IndexInSection = paragraphIndex - 1
                });
            }
        }

        if (paragraphs.Count > 0)
        {
            sections.Add(new DocumentSection
            {
                Id = $"s{sectionOrdinal}",
                Ordinal = sectionOrdinal,
                Heading = currentHeading,
                Paragraphs = paragraphs
            });
        }

        if (sections.Count == 0)
        {
            var allParagraphs = lines
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .Select((t, i) => new Paragraph
                {
                    Id = $"p0_{i}",
                    Text = t,
                    IndexInSection = i
                })
                .ToList();

            sections.Add(new DocumentSection
            {
                Id = "s0",
                Ordinal = 0,
                Paragraphs = allParagraphs
            });
        }

        var citations = ExtractCitations(text);

        return new AcademicDocument
        {
            DocumentId = documentId,
            FullText = text,
            RawSections = sections,
            Citations = citations
        };
    }

    private static List<CitationRef> ExtractCitations(string text)
    {
        var matches = CitationRegex().Matches(text);
        var citations = new List<CitationRef>();
        for (int i = 0; i < matches.Count; i++)
        {
            citations.Add(new CitationRef
            {
                Id = $"ref_{i}",
                RawText = matches[i].Groups[1].Value,
                SectionIndex = 0,
                ParagraphIndex = 0
            });
        }
        return citations;
    }

    [GeneratedRegex(@"^(?:Abstract|Introduction|Related\s+Work|Method|Results?|Discussion|Conclusion|References|Appendix|Acknowledgments)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex SectionHeadingRegex();

    [GeneratedRegex(@"\\cite\{([^}]+)\}")]
    private static partial Regex CitationRegex();
}

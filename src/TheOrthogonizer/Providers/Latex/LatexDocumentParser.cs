using System.Diagnostics;
using System.Text.RegularExpressions;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Latex;

public sealed partial class LatexDocumentParser : IDocumentParser
{
    private static readonly Lazy<bool> _pandocAvailable = new(PandocAvailable);

    public AcademicDocument Parse(byte[] content, string documentId)
    {
        var tex = System.Text.Encoding.UTF8.GetString(content);

        TexContentStore.Store(documentId, content);

        var resolvedTex = ResolveIncludes(tex, depth: 5);

        var citations = ExtractCitations(resolvedTex);

        var plainText = ConvertToPlainTextAsync(resolvedTex).GetAwaiter().GetResult();

        var rawSections = ParseSectionsFromPlainText(plainText);

        return new AcademicDocument
        {
            DocumentId = documentId,
            FullText = plainText,
            RawSections = rawSections,
            Citations = citations
        };
    }

    private static string ResolveIncludes(string tex, int depth)
    {
        if (depth <= 0)
            return tex;

        var baseDir = Environment.CurrentDirectory;
        if (!baseDir.EndsWith(Path.DirectorySeparatorChar))
            baseDir += Path.DirectorySeparatorChar;
        var result = ResolveIncludeRefs(tex, baseDir, depth, InputIncludeRegex());
        return result;
    }

    private static string ResolveIncludeRefs(string tex, string baseDir, int depth, Regex regex)
    {
        var result = tex;
        foreach (Match m in regex.Matches(tex))
        {
            var filename = m.Groups[1].Value.Trim();
            if (!filename.EndsWith(".tex", StringComparison.OrdinalIgnoreCase))
                filename += ".tex";

            var resolvedPath = Path.GetFullPath(Path.Combine(baseDir, filename));
            if (!resolvedPath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(resolvedPath, baseDir.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (File.Exists(resolvedPath))
            {
                var includedContent = File.ReadAllText(resolvedPath);
                var resolved = ResolveIncludes(includedContent, depth - 1);
                result = result.Replace(m.Value, resolved);
            }
        }

        return result;
    }

    private static List<CitationRef> ExtractCitations(string tex)
    {
        var citations = new List<CitationRef>();
        var index = 0;

        foreach (Match m in CiteRegex().Matches(tex))
        {
            var keys = m.Groups[1].Value
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (var key in keys)
            {
                citations.Add(new CitationRef
                {
                    Id = $"ref_{index++}",
                    RawText = key,
                    SectionIndex = 0,
                    ParagraphIndex = 0
                });
            }
        }

        foreach (Match m in BibitemRegex().Matches(tex))
        {
            citations.Add(new CitationRef
            {
                Id = $"ref_{index++}",
                RawText = m.Groups[1].Value,
                SectionIndex = 0,
                ParagraphIndex = 0
            });
        }

        return citations;
    }

    private static async Task<string> ConvertToPlainTextAsync(string tex)
    {
        if (_pandocAvailable.Value)
            return await ConvertViaPandocAsync(tex);

        return StripLatexCommands(tex);
    }

    private static bool PandocAvailable()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = OperatingSystem.IsWindows() ? "where" : "which",
                Arguments = "pandoc",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc == null) return false;
            proc.WaitForExit(5000);
            return proc.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<string> ConvertViaPandocAsync(string tex)
    {
        var tempFile = Path.GetTempFileName() + ".tex";
        try
        {
            await File.WriteAllTextAsync(tempFile, tex);

            var psi = new ProcessStartInfo
            {
                FileName = "pandoc",
                Arguments = $"\"{tempFile}\" -f latex+raw_tex -t plain --wrap=none -o -",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start pandoc");

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                var error = await process.StandardError.ReadToEndAsync();
                throw new InvalidOperationException(
                    $"Pandoc failed with exit code {process.ExitCode}: {error}");
            }

            return await outputTask;
        }
        finally
        {
            try { File.Delete(tempFile); } catch { }
        }
    }

    private static string StripLatexCommands(string tex)
    {
        var result = tex;

        result = LatexCommentRegex().Replace(result, "");
        result = BeginEnvRegex().Replace(result, "");
        result = EndEnvRegex().Replace(result, "");
        result = LatexComplexCommandRegex().Replace(result, "");
        result = LatexSimpleCommandRegex().Replace(result, "");
        result = MultiNewlineRegex().Replace(result, "\n\n");

        return result.Trim();
    }

    private static List<DocumentSection> ParseSectionsFromPlainText(string text)
    {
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

        return sections;
    }

    [GeneratedRegex(@"\\(?:input|include)\{(.+?)\}", RegexOptions.Singleline)]
    private static partial Regex InputIncludeRegex();

    [GeneratedRegex(@"\\cite(?:\[.*?\])*\{([^}]+)\}", RegexOptions.Singleline)]
    private static partial Regex CiteRegex();

    [GeneratedRegex(@"\\bibitem\{(.+?)\}", RegexOptions.Singleline)]
    private static partial Regex BibitemRegex();

    [GeneratedRegex(@"^(?:Abstract|Introduction|Related\s+Work|Method|Results?|Discussion|Conclusion|References|Appendix|Acknowledgments)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex SectionHeadingRegex();

    [GeneratedRegex(@"%.*$", RegexOptions.Multiline)]
    private static partial Regex LatexCommentRegex();

    [GeneratedRegex(@"\\begin\{.+?\}")]
    private static partial Regex BeginEnvRegex();

    [GeneratedRegex(@"\\end\{.+?\}")]
    private static partial Regex EndEnvRegex();

    [GeneratedRegex(@"\\[a-zA-Z]+\s*(\[.*?\]|\{.*?\})+")]
    private static partial Regex LatexComplexCommandRegex();

    [GeneratedRegex(@"\\[a-zA-Z]+\{.*?\}")]
    private static partial Regex LatexSimpleCommandRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex MultiNewlineRegex();
}

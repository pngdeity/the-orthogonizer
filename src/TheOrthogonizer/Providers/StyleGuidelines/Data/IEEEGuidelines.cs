using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.StyleGuidelines.Data;

public static class IEEEGuidelines
{
    public static List<StyleGuidelineEntry> All() =>
    [
        // ── Headings ──
        new()
        {
            EntryId = "ieee-h1", Category = "Headings",
            Rule = "Primary section headings must use uppercase Roman numerals followed by the heading in Title Case, centered and in 10pt bold.",
            Example = "I. INTRODUCTION",
            CounterExample = "1. Introduction"
        },
        new()
        {
            EntryId = "ieee-h2", Category = "Headings",
            Rule = "Subsection headings use uppercase letters followed by the heading in Title Case, italic and left-aligned.",
            Example = "A. Data Collection Procedure",
            CounterExample = "a. data collection procedure"
        },
        new()
        {
            EntryId = "ieee-h3", Category = "Headings",
            Rule = "Sub-subsection headings use Arabic numerals followed by the heading in Title Case, italic and left-aligned with a closing parenthesis.",
            Example = "1) Survey Instrument Design",
            CounterExample = "1. survey instrument design"
        },
        new()
        {
            EntryId = "ieee-h4", Category = "Headings",
            Rule = "Section headings must use Title Case capitalization — capitalize all major words and lowercase articles, coordinating conjunctions, and prepositions of four letters or fewer.",
            Example = "Methodology for Gradient-Based Optimization",
            CounterExample = "Methodology for gradient-based optimization"
        },
        new()
        {
            EntryId = "ieee-h5", Category = "Headings",
            Rule = "There must be no blank lines between a section heading and the following text.",
            Example = "I. INTRODUCTION\nDeep learning has transformed...",
            CounterExample = "I. INTRODUCTION\n\nDeep learning has transformed..."
        },
        new()
        {
            EntryId = "ieee-h6", Category = "Headings",
            Rule = "The heading hierarchy must be strictly observed: Roman numerals for primary, uppercase letters for secondary, Arabic numerals for tertiary.",
            Example = "I. → A. → 1)",
            CounterExample = "I. → 1. → a)"
        },

        // ── Citations ──
        new()
        {
            EntryId = "ieee-c1", Category = "Citation",
            Rule = "In-text citations must use IEEE numeric format with square brackets: [1], [2]–[5], [3, 7].",
            Example = "As demonstrated in [1] and [3]–[5]",
            CounterExample = "As demonstrated in (Smith, 2020)"
        },
        new()
        {
            EntryId = "ieee-c2", Category = "Citation",
            Rule = "Citations must be numbered sequentially in order of first appearance in the text.",
            Example = "First cited work → [1], second → [2]",
            CounterExample = "First cited work → [3], second → [1]"
        },
        new()
        {
            EntryId = "ieee-c3", Category = "Citation",
            Rule = "When citing multiple references at once, use a single bracketed list separated by commas or en-dashes for ranges.",
            Example = "[1], [3, 5], [7]–[9]",
            CounterExample = "[1][3][5][7]-[9]"
        },
        new()
        {
            EntryId = "ieee-c4", Category = "Citation",
            Rule = "Each reference cited in the text must appear in the reference list, and each reference list entry must have at least one corresponding in-text citation.",
            Example = null,
            CounterExample = "Reference [12] appears in the list but is never cited"
        },
        new()
        {
            EntryId = "ieee-c5", Category = "Citation",
            Rule = "Self-citations are permitted but should be reasonable — generally no more than 20% of total references.",
            Example = null,
            CounterExample = "15 of 20 references are self-citations"
        },

        // ── References ──
        new()
        {
            EntryId = "ieee-r1", Category = "References",
            Rule = "Reference list entries for journal articles must follow the format: [Number] First M. Last, \"Title,\" Journal Name, vol. X, no. Y, pp. Z–W, Month Year.",
            Example = "[1] J. K. Author, \"Novel pruning method,\" IEEE Trans. Neural Netw., vol. 10, no. 3, pp. 100–115, May 2023.",
            CounterExample = "[1] Author, J.K. (2023). Novel pruning method. IEEE Trans. Neural Netw."
        },
        new()
        {
            EntryId = "ieee-r2", Category = "References",
            Rule = "Reference list entries for conference papers: [Number] First M. Last, \"Title,\" in Proc. Conf. Name, City, Country, Month Year, pp. X–Y.",
            Example = "[2] A. B. Researcher, \"Efficient compression,\" in Proc. Int. Conf. Mach. Learn., Vancouver, Canada, Jul. 2024, pp. 450–459.",
            CounterExample = null
        },
        new()
        {
            EntryId = "ieee-r3", Category = "References",
            Rule = "Reference list must be numbered and ordered by appearance in the text. Do not alphabetize.",
            Example = "[1] → first cited, [2] → second cited",
            CounterExample = "Alphabetical by author surname"
        },
        new()
        {
            EntryId = "ieee-r4", Category = "References",
            Rule = "Reference list must be placed before any appendices and after the conclusion.",
            Example = "V. CONCLUSION → REFERENCES → APPENDIX A",
            CounterExample = "V. CONCLUSION → APPENDIX A → REFERENCES"
        },

        // ── Abstract ──
        new()
        {
            EntryId = "ieee-a1", Category = "Abstract",
            Rule = "The abstract must not exceed 250 words and must be a single paragraph.",
            Example = null,
            CounterExample = "Abstract exceeding 250 words or split into multiple paragraphs"
        },
        new()
        {
            EntryId = "ieee-a2", Category = "Abstract",
            Rule = "The abstract section must be labeled with 'Abstract' as a primary heading (centered, bold, 10pt), not a numbered section.",
            Example = "Abstract",
            CounterExample = "I. ABSTRACT"
        },
        new()
        {
            EntryId = "ieee-a3", Category = "Abstract",
            Rule = "The abstract must summarize the problem, approach, key results, and significance — all four elements required.",
            Example = "Contains: problem statement, method description, key finding, and broader impact",
            CounterExample = "Abstract that describes only the method with no results mentioned"
        },

        // ── Keywords ──
        new()
        {
            EntryId = "ieee-k1", Category = "Keywords",
            Rule = "A 'Keywords' entry must appear immediately after the abstract, formatted as an italic line beginning with 'Keywords—' followed by a comma-separated list.",
            Example = "Keywords—Neural networks, pruning, compression, gradient methods",
            CounterExample = "Key words: neural networks; pruning; compression"
        },
        new()
        {
            EntryId = "ieee-k2", Category = "Keywords",
            Rule = "Provide 3 to 8 keywords that are not already present in the paper title.",
            Example = "Title: 'Gradient-Based Pruning' → Keywords: model compression, sparsity, deep learning",
            CounterExample = "Title: 'Gradient-Based Pruning' → Keywords: gradient, pruning, neural networks"
        },

        // ── Section Structure ──
        new()
        {
            EntryId = "ieee-s1", Category = "Structure",
            Rule = "Papers must include the following major sections: Introduction, Methodology or Approach, Results, Discussion or Analysis, Conclusion, and References.",
            Example = "I. INTRODUCTION → II. METHODOLOGY → III. RESULTS → IV. DISCUSSION → V. CONCLUSION → REFERENCES",
            CounterExample = "Missing Methodology section"
        },
        new()
        {
            EntryId = "ieee-s2", Category = "Structure",
            Rule = "The Introduction section must state the problem, summarize related work, identify the research gap, and state the contribution.",
            Example = "Problem → prior work → gap → our contribution",
            CounterExample = "Introduction that jumps directly to contributions without context"
        },
        new()
        {
            EntryId = "ieee-s3", Category = "Structure",
            Rule = "The Conclusion section must not introduce new results or contain citations — it should summarize and discuss implications only.",
            Example = "Summary of findings and future directions",
            CounterExample = "Conclusion citing [12] and presenting new data"
        },
        new()
        {
            EntryId = "ieee-s4", Category = "Structure",
            Rule = "An Acknowledgment section is optional and must appear after the Conclusion and before the References, with the heading 'ACKNOWLEDGMENT' (centered, no numbering).",
            Example = "ACKNOWLEDGMENT\nThis work was supported by...",
            CounterExample = "Acknowledgment appearing as a numbered section"
        },

        // ── Figures and Tables ──
        new()
        {
            EntryId = "ieee-f1", Category = "Figures",
            Rule = "Figure captions must be centered below the figure, using the format 'Fig. N. Caption text in sentence case.' where N is the sequential figure number.",
            Example = "Fig. 1. Architecture of the proposed pruning framework.",
            CounterExample = "Figure 1: Architecture of the Proposed Pruning Framework"
        },
        new()
        {
            EntryId = "ieee-f2", Category = "Figures",
            Rule = "Table captions must be centered above the table, using the format 'TABLE N: Caption text in Title Case'.",
            Example = "TABLE I: Performance Comparison Across Datasets",
            CounterExample = "Table 1. performance comparison across datasets"
        },
        new()
        {
            EntryId = "ieee-f3", Category = "Figures",
            Rule = "All figures and tables must be referenced in the text before they appear and must appear as close as practical to their first reference.",
            Example = "\"As shown in Fig. 1, the architecture...\" then Fig. 1 appears soon after",
            CounterExample = "Fig. 3 is referenced for the first time on page 8 but appears on page 3"
        },
        new()
        {
            EntryId = "ieee-f4", Category = "Figures",
            Rule = "Figures must have a minimum resolution of 300 dpi and labels must be legible at final publication size (single column: 3.5 in, double column: 7.16 in).",
            Example = null,
            CounterExample = "Blurry figure with illegible axis labels"
        },
        new()
        {
            EntryId = "ieee-f5", Category = "Figures",
            Rule = "Each axis in a graph must be labeled with the variable name and units in parentheses.",
            Example = "Accuracy (%)",
            CounterExample = "Accuracy"
        },

        // ── Equations ──
        new()
        {
            EntryId = "ieee-e1", Category = "Equations",
            Rule = "Equations must be numbered sequentially in parentheses, right-aligned, using the format (N) where N is the equation number.",
            Example = "E = mc²                                   (1)",
            CounterExample = "E = mc²                                   Eq. 1"
        },
        new()
        {
            EntryId = "ieee-e2", Category = "Equations",
            Rule = "All variables in equations must be defined in the text immediately following the equation or in a nomenclature list.",
            Example = "\"where E denotes energy, m denotes mass, and c denotes the speed of light\"",
            CounterExample = "Equation presented with undefined variable L"
        },
        new()
        {
            EntryId = "ieee-e3", Category = "Equations",
            Rule = "Scalar variables must use italic typeface; vectors and matrices must be bold. Refer to IEEE editorial style manual for naming conventions.",
            Example = "Scalar: x, Vector: x, Matrix: X",
            CounterExample = "Vectors and scalars in the same typeface"
        },

        // ── Page Limits and Formatting ──
        new()
        {
            EntryId = "ieee-p1", Category = "Formatting",
            Rule = "Regular papers must not exceed 12 pages in the final two-column format including all figures, tables, and references.",
            Example = null,
            CounterExample = "Paper is 14 pages in two-column format"
        },
        new()
        {
            EntryId = "ieee-p2", Category = "Formatting",
            Rule = "The document must use two-column format with 10pt Times New Roman (or equivalent) font, single-spaced, with 0.75-inch margins on all sides.",
            Example = null,
            CounterExample = "Single-column format or non-standard margins"
        },
        new()
        {
            EntryId = "ieee-p3", Category = "Formatting",
            Rule = "The first page must include the paper title (centered, 24pt), author names (centered, 11pt), and affiliation (centered, 10pt, italic).",
            Example = "Title in 24pt bold followed by author list in 11pt",
            CounterExample = "Missing author affiliations on first page"
        },
        new()
        {
            EntryId = "ieee-p4", Category = "Formatting",
            Rule = "A 100-word author biography with photograph is required for each author, placed at the end of the paper after references.",
            Example = "Author Name (M'18) received the B.S. degree...",
            CounterExample = "Author biographies are completely omitted"
        },
        new()
        {
            EntryId = "ieee-p5", Category = "Formatting",
            Rule = "Page numbers must appear centered at the bottom (footer) of each page.",
            Example = null,
            CounterExample = "Pages with no visible page numbers"
        },
        new()
        {
            EntryId = "ieee-p6", Category = "Formatting",
            Rule = "The first footnote on the first page must include the manuscript receipt date, revision date, and acceptance date placeholder.",
            Example = "Manuscript received January 10, 2025; revised March 5, 2025; accepted March 20, 2025.",
            CounterExample = "Publication history footnote missing entirely"
        },

        // ── General ──
        new()
        {
            EntryId = "ieee-g1", Category = "Formatting",
            Rule = "Use American English spelling consistently throughout the paper: 'color' not 'colour', 'modeling' not 'modelling'.",
            Example = "color, modeling, analyze, center",
            CounterExample = "colour, modelling, analyse, centre"
        },
        new()
        {
            EntryId = "ieee-g2", Category = "Formatting",
            Rule = "Numbers less than 10 should be spelled out in running text unless they are measurements with units.",
            Example = "three experiments, but 3.5 mm",
            CounterExample = "3 experiments were conducted"
        },
        new()
        {
            EntryId = "ieee-g3", Category = "Formatting",
            Rule = "Acronyms must be spelled out at first use with the acronym in parentheses, then the acronym alone may be used thereafter.",
            Example = "Convolutional Neural Network (CNN) was used. The CNN achieved...",
            CounterExample = "CNN was used... (CNN never defined)"
        }
    ];
}

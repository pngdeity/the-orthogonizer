using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.StyleGuidelines.Data;

public static class ACMGuidelines
{
    public static List<StyleGuidelineEntry> All() =>
    [
        // ── Headings ──
        new()
        {
            EntryId = "acm-h1", Category = "Headings",
            Rule = "ACM uses a three-level numbered heading system: 1, 1.1, 1.1.1. Top-level headings are bold, second-level are italic, third-level are italic and indented.",
            Example = "1. INTRODUCTION\n1.1 Background\n1.1.1 Prior Work",
            CounterExample = "I. Introduction\nA. Background"
        },
        new()
        {
            EntryId = "acm-h2", Category = "Headings",
            Rule = "Section headings must use Title Case with all major words capitalized. Articles and prepositions of four or fewer letters are lowercase.",
            Example = "A Survey of Machine Learning Methods for Code Generation",
            CounterExample = "A survey of machine learning methods for code generation"
        },
        new()
        {
            EntryId = "acm-h3", Category = "Headings",
            Rule = "The section 'ABSTRACT' (in all caps and bold) must be the first section, followed by 'CCS Concepts', followed by 'KEYWORDS'.",
            Example = "ABSTRACT\nCCS Concepts: ...\nKEYWORDS\n1. INTRODUCTION",
            CounterExample = "1. INTRODUCTION preceded by abstract but missing CCS Concepts"
        },

        // ── Citations ──
        new()
        {
            EntryId = "acm-c1", Category = "Citation",
            Rule = "ACM in-text citations use sequential numeric format in square brackets: [1], [2, 4], [3–7].",
            Example = "Prior work [1, 4, 7] has shown...",
            CounterExample = "Prior work (Doe et al., 2023) has shown..."
        },
        new()
        {
            EntryId = "acm-c2", Category = "Citation",
            Rule = "References must be listed in the order they are first cited, numbered sequentially.",
            Example = "[1] first cited, [2] second cited, etc.",
            CounterExample = "References alphabetized by author surname"
        },
        new()
        {
            EntryId = "acm-c3", Category = "Citation",
            Rule = "Author names in references use 'First Last' format (not 'Last, First' or 'LAST, F.').",
            Example = "John Smith and Jane Doe",
            CounterExample = "Smith, J. and Doe, J."
        },

        // ── References ──
        new()
        {
            EntryId = "acm-r1", Category = "References",
            Rule = "ACM reference format for journal articles: [N] Author Name and Author Name. Year. Title. Journal Name Volume, Issue (Month Year), page range. DOI: ...",
            Example = "[1] Alice Chen and Bob Liu. 2024. Efficient Neural Compression. ACM Trans. Archit. Code Optim. 21, 3 (Jun. 2024), 1–22. DOI: 10.1145/...",
            CounterExample = null
        },
        new()
        {
            EntryId = "acm-r2", Category = "References",
            Rule = "ACM reference format for conference papers: [N] Author Name and Author Name. Year. Title. In Proceedings of Conference (City, Country, Month Year). Publisher, page range. DOI: ...",
            Example = "[2] David Park. 2023. Gradient Pruning. In Proc. ICML (Honolulu, HI, Jul. 2023). ACM, 450–460. DOI: ...",
            CounterExample = null
        },

        // ── Abstract ──
        new()
        {
            EntryId = "acm-a1", Category = "Abstract",
            Rule = "The abstract must be a single paragraph of approximately 150–250 words, containing the problem, approach, key results, and conclusion.",
            Example = null,
            CounterExample = "Abstract split into multiple paragraphs"
        },
        new()
        {
            EntryId = "acm-a2", Category = "Abstract",
            Rule = "The abstract heading must be 'ABSTRACT' in all caps, bold, and must not be numbered.",
            Example = "ABSTRACT",
            CounterExample = "I. ABSTRACT or Abstract"
        },

        // ── CCS Concepts and Keywords ──
        new()
        {
            EntryId = "acm-k1", Category = "Keywords",
            Rule = "'CCS Concepts' section must appear immediately after the abstract with classifications from the ACM Computing Classification System (2012 revision).",
            Example = "CCS Concepts: • Computing methodologies → Machine learning; • Software and its engineering → Software verification",
            CounterExample = "CCS Concepts section missing or using non-ACM taxonomy"
        },
        new()
        {
            EntryId = "acm-k2", Category = "Keywords",
            Rule = "'KEYWORDS' (all caps, bold) must appear as a separate line after CCS Concepts, with a comma-separated list of at least 3 keywords.",
            Example = "KEYWORDS\nneural networks, model compression, structured pruning",
            CounterExample = null
        },

        // ── Section Structure ──
        new()
        {
            EntryId = "acm-s1", Category = "Structure",
            Rule = "Papers must contain: Abstract, CCS Concepts, Keywords, Introduction, related work (optional as separate section), methodology or approach, evaluation or results, discussion, conclusion, acknowledgments (optional), and references.",
            Example = null,
            CounterExample = "Paper missing evaluation/results section"
        },
        new()
        {
            EntryId = "acm-s2", Category = "Structure",
            Rule = "ACM encourages a structured or semi-structured abstract for empirical studies: Background, Objective, Method, Results, Conclusions.",
            Example = "Background: ... Objective: ... Method: ... Results: ... Conclusions: ...",
            CounterExample = null
        },
        new()
        {
            EntryId = "acm-s3", Category = "Structure",
            Rule = "An 'Artifacts' or 'Data Availability' section is strongly recommended to describe where code, data, and supplementary materials can be accessed.",
            Example = "Our implementation and datasets are available at https://github.com/...",
            CounterExample = "No mention of code or data availability"
        },
        new()
        {
            EntryId = "acm-s4", Category = "Structure",
            Rule = "An 'Ethical Considerations' section is recommended for studies involving human subjects, personal data, or potential societal impact.",
            Example = "This study did not involve human subjects. No personally identifiable information was collected.",
            CounterExample = "Study involving user data but no ethical statement"
        },

        // ── Figures and Tables ──
        new()
        {
            EntryId = "acm-f1", Category = "Figures",
            Rule = "Figure captions go below the figure in sentence case, bold label 'Figure N.' followed by the description.",
            Example = "Figure 1. The proposed architecture with three processing stages.",
            CounterExample = "Fig. 1. The proposed architecture"
        },
        new()
        {
            EntryId = "acm-f2", Category = "Figures",
            Rule = "Table captions go above the table in sentence case, bold label 'Table N.' followed by the description.",
            Example = "Table 1. Performance comparison on three benchmark datasets.",
            CounterExample = "TABLE I: Performance Comparison"
        },

        // ── Equations ──
        new()
        {
            EntryId = "acm-e1", Category = "Equations",
            Rule = "ACM equations are numbered in parentheses on the right margin: (1), (2), etc. Multi-line equations use letters: (1a), (1b).",
            Example = "f(x) = x² + 3x + 2                      (1)",
            CounterExample = "f(x) = x² + 3x + 2                       Eq. 1"
        },

        // ── Page Limits ──
        new()
        {
            EntryId = "acm-p1", Category = "Formatting",
            Rule = "ACM full research papers typically have an 8–10 page limit (excluding references) in the ACM standard template (single-column, 9pt).",
            Example = null,
            CounterExample = "14 pages excluding references"
        },
        new()
        {
            EntryId = "acm-p2", Category = "Formatting",
            Rule = "ACM proceedings use the ACM Primary Article Template (single-column) at 9pt. Alternative two-column formats are used for some specific conferences.",
            Example = null,
            CounterExample = "Paper formatted with 11pt font and custom margins"
        },

        // ── General ──
        new()
        {
            EntryId = "acm-g1", Category = "Formatting",
            Rule = "ACM encourages use of inclusive language — avoid gendered pronouns when referring to generic users, use 'they' as singular pronoun or restructure the sentence.",
            Example = "The user should configure their preferences.",
            CounterExample = "The user should configure his preferences."
        },
        new()
        {
            EntryId = "acm-g2", Category = "Formatting",
            Rule = "Use of the first person ('we', 'our') is acceptable and encouraged in ACM papers to describe the authors' contributions and decisions.",
            Example = "We designed a novel optimization algorithm.",
            CounterExample = "The authors designed a novel optimization algorithm."
        },
        new()
        {
            EntryId = "acm-g3", Category = "Formatting",
            Rule = "All ACM papers must include an ACM Reference Format block on the first page left column, containing author names, year, title, conference/journal, and DOI.",
            Example = "ACM Reference Format:\nAlice Chen and Bob Liu. 2024. Efficient Neural Compression. ACM Trans. Archit. Code Optim. 21, 3, Article 15, 22 pages. DOI: 10.1145/...",
            CounterExample = "Reference format block missing entirely"
        }
    ];
}

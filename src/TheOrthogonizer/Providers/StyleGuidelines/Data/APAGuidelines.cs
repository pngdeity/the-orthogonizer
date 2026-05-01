using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.StyleGuidelines.Data;

public static class APAGuidelines
{
    public static List<StyleGuidelineEntry> All() =>
    [
        // ── Headings ──
        new()
        {
            EntryId = "apa-h1", Category = "Headings",
            Rule = "APA 7th uses five heading levels: Level 1 (centered, bold, Title Case), Level 2 (left-aligned, bold, Title Case), Level 3 (left-aligned, bold italic, Title Case), Level 4 (indented, bold, Title Case, ends with period), Level 5 (indented, bold italic, Title Case, ends with period). Do not use numbers or letters to label headings.",
            Example = "Method\n\nParticipants\n\nMeasures\n\nDemographic questionnaire. Participants completed...\n\nOpen-ended items. The survey included...",
            CounterExample = "1. Method\n1.1. Participants"
        },
        new()
        {
            EntryId = "apa-h2", Category = "Headings",
            Rule = "Level 1 headings must be centered, bold, in Title Case, and must not be numbered. APA 7th does not label the Introduction; the paper title is repeated on the first page of text as a Level 1 heading.",
            Example = "Method",
            CounterExample = "I. METHOD"
        },
        new()
        {
            EntryId = "apa-h3", Category = "Headings",
            Rule = "Headings must use Title Case: capitalize all major words (nouns, verbs, adjectives, adverbs, pronouns) and lowercase minor words (articles, coordinating conjunctions, prepositions) unless they are the first or last word of the heading.",
            Example = "Effects of Sleep Deprivation on Cognitive Performance",
            CounterExample = "Effects of sleep deprivation on cognitive performance"
        },
        new()
        {
            EntryId = "apa-h4", Category = "Headings",
            Rule = "The heading hierarchy must be strictly observed: Level 1 → Level 2 → Level 3 → Level 4 → Level 5. Never skip a level; always start with Level 1. Subheadings at each level must have at least two instances if used at all.",
            Example = "Method (L1)\nParticipants (L2)\nMeasures (L2)\nCognitive tasks (L3)\nSelf-report scales (L3)\nProcedure (L2)",
            CounterExample = "Method (L1) → Cognitive tasks (L3) with no L2 in between"
        },

        // ── Citations ──
        new()
        {
            EntryId = "apa-c1", Category = "Citation",
            Rule = "In-text citations must use author-date format: (Author, Year) for parenthetical or Author (Year) for narrative. For two authors, use '&' inside parentheses and 'and' in narrative: (Smith & Jones, 2020) or Smith and Jones (2020). For three or more authors, use 'et al.' from the first citation: (Smith et al., 2020).",
            Example = "Recent work (Chen & Liu, 2024) demonstrates that...\nChen and Liu (2024) found that...\n(Wang et al., 2023)",
            CounterExample = "Recent work [1] demonstrates..."
        },
        new()
        {
            EntryId = "apa-c2", Category = "Citation",
            Rule = "Direct quotations require page number: (Author, Year, p. X) for single page or (Author, Year, pp. X–Y) for page range. Paraphrased material does not require page numbers but is encouraged for long or complex works.",
            Example = "(Smith, 2023, p. 45) or (Smith, 2023, pp. 45–47)",
            CounterExample = "Smith (2023) argued the point without a page number for a direct quote"
        },
        new()
        {
            EntryId = "apa-c3", Category = "Citation",
            Rule = "When citing multiple works in the same parentheses, order them alphabetically by first author surname and separate with semicolons: (Adams, 2019; Brown & Green, 2020; Chen et al., 2022).",
            Example = "(Adams, 2019; Brown & Green, 2020; Chen et al., 2022)",
            CounterExample = "(Chen et al., 2022, Adams, 2019, Brown & Green, 2020)"
        },
        new()
        {
            EntryId = "apa-c4", Category = "Citation",
            Rule = "Each reference cited in the text must appear in the reference list, and each reference list entry must be cited at least once in the text. References to personal communications (email, interviews) are cited in-text only and do not appear in the reference list.",
            Example = null,
            CounterExample = "Reference list contains 45 entries but only 30 are cited in the text"
        },

        // ── References ──
        new()
        {
            EntryId = "apa-r1", Category = "References",
            Rule = "The reference list must use a 0.5-inch hanging indent (first line flush left, subsequent lines indented), be double-spaced, and be alphabetized by the first author's surname. Apply letter suffixes (2020a, 2020b) to multiple works by the same first author in the same year.",
            Example = "Smith, J. A. (2020a). First article...\nSmith, J. A. (2020b). Second article...",
            CounterExample = "References numbered and ordered by appearance in text"
        },
        new()
        {
            EntryId = "apa-r2", Category = "References",
            Rule = "Journal article reference format: Author, A. A., & Author, B. B. (Year). Title of article in sentence case. Title of Periodical in Italics and Title Case, Volume in Italics(Issue), page–page. https://doi.org/xxxx",
            Example = "Chen, A., & Liu, B. (2024). Efficient neural compression for edge devices. Journal of Machine Learning Research, 25(3), 112–138. https://doi.org/10.1234/example",
            CounterExample = "A. Chen and B. Liu, \"Efficient Neural Compression for Edge Devices,\" J. Mach. Learn. Res., vol. 25, no. 3, pp. 112–138, 2024."
        },
        new()
        {
            EntryId = "apa-r3", Category = "References",
            Rule = "DOIs must be presented as hyperlinks in the format https://doi.org/xxxx (not 'DOI: 10.xxxx' or 'doi:10.xxxx'). Include DOIs for all works that have them. Do not include a retrieval date for DOIs (DOIs are stable); include a retrieval date only for web pages that may change.",
            Example = "https://doi.org/10.1037/arc0000014",
            CounterExample = "DOI: 10.1037/arc0000014 or doi:10.1037/arc0000014"
        },
        new()
        {
            EntryId = "apa-r4", Category = "References",
            Rule = "In references, journal names and volume numbers must be italicized with Title Case; book titles must be italicized with sentence case. Article and chapter titles use sentence case (only first word, proper nouns, and first word after colon/dash capitalized) without italics or quotation marks.",
            Example = "Smith, J. (2023). Understanding deep learning: A comprehensive guide. MIT Press.",
            CounterExample = "Smith, J. (2023). Understanding Deep Learning: A Comprehensive Guide. MIT Press."
        },
        new()
        {
            EntryId = "apa-r5", Category = "References",
            Rule = "Author names in references: surname followed by comma and initials with periods and spaces. Use comma before ampersand for final author. List up to 20 authors; for 21+ authors, list first 19, insert ellipsis (...), then list the final author (no ampersand before the final author in this case).",
            Example = "Smith, J. A., Jones, B. C., & Lee, D. E.\nAuthor1, A. ... Author22, Z.",
            CounterExample = "Smith, JA, Jones BC and Lee DE"
        },

        // ── Abstract and Keywords ──
        new()
        {
            EntryId = "apa-a1", Category = "Abstract",
            Rule = "The abstract must be a single paragraph of 150–250 words on a separate page (page 2) with the heading 'Abstract' centered and bold at the top. It must summarize the research problem, participants/subjects, method, results, conclusions, and implications.",
            Example = "Abstract\n\nThis study examined... Participants (N = 120) completed... Results showed... These findings suggest...",
            CounterExample = "Abstract summarized in 80 words with no mention of method or participants"
        },
        new()
        {
            EntryId = "apa-k1", Category = "Keywords",
            Rule = "Keywords must appear on the line immediately below the abstract paragraph, indented 0.5 inches, italicized, in the format: Keywords: keyword1, keyword2, keyword3. Provide 3–5 keywords that are not already present in the title to improve discoverability.",
            Example = "Keywords: sparsity, model compression, gradient-based pruning, deep neural networks",
            CounterExample = "Keywords: pruning, neural network, compression (all words from title)"
        },

        // ── Section Structure ──
        new()
        {
            EntryId = "apa-s1", Category = "Structure",
            Rule = "Standard APA 7th empirical paper sections: Title Page (page 1), Abstract (page 2), Introduction (begins on page 3, no heading label), Method (with Participants, Materials/Measures, and Procedure subsections), Results, Discussion, References, and optionally Footnotes, Tables, and Figures at the end.",
            Example = "Title Page → Abstract → [Title repeated] → Method → Results → Discussion → References → Tables → Figures",
            CounterExample = "Paper missing Method section or combining Results and Discussion into one section"
        },
        new()
        {
            EntryId = "apa-s2", Category = "Structure",
            Rule = "The Method section must include these subsections: Participants (demographics, sampling, inclusion criteria), Materials or Measures (instruments, apparatus, reliability/validity), and Procedure (step-by-step description, design, manipulations). Each must provide sufficient detail for independent replication.",
            Example = "Participants\n\nData were collected from 150 undergraduate students (75 female, M_age = 20.3, SD = 2.1)...\n\nMaterials\n\nThe Beck Depression Inventory-II...\n\nProcedure\n\nParticipants were randomly assigned...",
            CounterExample = "Method section with no description of participants or measures"
        },
        new()
        {
            EntryId = "apa-s3", Category = "Structure",
            Rule = "The Discussion section must: (1) restate the hypothesis and state whether it was supported, (2) interpret results in context of prior work, (3) address limitations and alternative explanations, (4) discuss implications and generalizability, and (5) suggest future research directions. Do not introduce new results or references in the Discussion.",
            Example = "Consistent with our hypothesis, the results indicate... This finding extends prior work by... However, several limitations should be noted... Future research should examine...",
            CounterExample = "Discussion section that introduces new statistical tests not reported in Results"
        },

        // ── Figures and Tables ──
        new()
        {
            EntryId = "apa-f1", Category = "Figures",
            Rule = "Figure labels must be bold, flush left, above the figure: Figure 1 (not Fig. or Figure 1.). Figure captions go below the figure: italic 'Figure 1.' followed by a brief descriptive title in Title Case, then the caption in sentence case. Number figures in the order they are first referenced.",
            Example = "Figure 1\n[figure image]\nFigure 1. Mean Reaction Time by Condition. Error bars represent ±1 SE.",
            CounterExample = "Fig. 1. Mean reaction time by condition (caption above the figure)"
        },
        new()
        {
            EntryId = "apa-f2", Category = "Figures",
            Rule = "Table labels must be bold, flush left, above the table: Table 1 (not Table 1.). Table titles are in italic Title Case on the next line. Tables must use horizontal borders only — no vertical borders, no shading. Table notes (general, specific, probability) go below the table.",
            Example = "Table 1\nDescriptive Statistics and Correlations for Study Variables\n[table with horizontal lines only]\nNote. N = 120. *p < .05. **p < .01.",
            CounterExample = "Table with gridlines, vertical borders, or Excel-style cell shading"
        },
        new()
        {
            EntryId = "apa-f3", Category = "Figures",
            Rule = "All tables and figures must be referenced in the text by number before they appear, and must follow the References section (each on its own page with its label). In-text references use the format: 'as shown in Table 1' or '(see Figure 2)' — do not write 'the table below' or 'the figure above.'",
            Example = "As shown in Table 1, the experimental group outperformed...",
            CounterExample = "The table below shows the results... (referencing position rather than number)"
        },

        // ── Statistics ──
        new()
        {
            EntryId = "apa-st1", Category = "Statistics",
            Rule = "Statistical symbols must be italicized: N, M, SD, t, F, p, r, d, η². Greek letters (χ², α, β, η²) and subscripts that are identifiers (not variables) are not italicized. Place a space before and after operators (=, <, >).",
            Example = "t(48) = 3.45, p = .002, d = 0.72",
            CounterExample = "t(48)=3.45,p=.002 (no italicization, no spaces around operators)"
        },
        new()
        {
            EntryId = "apa-st2", Category = "Statistics",
            Rule = "Report exact p-values to two or three decimal places (e.g., p = .032, p = .001). If p < .001, report as 'p < .001'. Never report p = .000. When reporting non-significant results, report exact p-values when possible (e.g., p = .078).",
            Example = "t(30) = 2.15, p = .041; F(2, 60) = 0.45, p = .641",
            CounterExample = "p = 0.0000 or p = .00 or 'the result was significant' without reporting test statistic or effect size"
        },
        new()
        {
            EntryId = "apa-st3", Category = "Statistics",
            Rule = "Report effect sizes and confidence intervals alongside all primary inferential statistics. For t-tests, report Cohen's d. For ANOVA, report η² or partial η². For correlations, report r. Report 95% confidence intervals for effect sizes and key parameter estimates. Include sample sizes and descriptive statistics (M, SD) for all groups.",
            Example = "The experimental group (M = 12.45, SD = 3.21, n = 40) scored significantly higher than the control group (M = 9.87, SD = 2.98, n = 38), t(76) = 3.67, p < .001, d = 0.83, 95% CI [0.37, 1.29].",
            CounterExample = "The experimental group scored significantly higher than the control group (p < .05)."
        },

        // ── Page Formatting ──
        new()
        {
            EntryId = "apa-p1", Category = "Formatting",
            Rule = "APA 7th requires 1-inch margins on all sides, a consistent serif font (12pt Times New Roman, 11pt Georgia) or sans-serif font (11pt Calibri, 11pt Arial, 10pt Lucida Sans Unicode), and double-spacing throughout the entire document including references and block quotations.",
            Example = null,
            CounterExample = "Single-spaced document with 1.5-inch margins and 10pt monospace font"
        },
        new()
        {
            EntryId = "apa-p2", Category = "Formatting",
            Rule = "A running head (shortened title, maximum 50 characters, ALL CAPS) must appear on every page in the header flush left. Page numbers appear flush right on every page. For professional papers, the running head includes 'RUNNING HEAD:' only on the title page in APA 6th; APA 7th requires no such label.",
            Example = "EFFECTS OF SLEEP DEPRIVATION                                   1",
            CounterExample = "Running head: EFFECTS OF SLEEP DEPRIVATION (label no longer used in APA 7th)"
        },
        new()
        {
            EntryId = "apa-p3", Category = "Formatting",
            Rule = "Title page (page 1) for student papers must include in order, centered and double-spaced in the upper half: paper title (bold, Title Case), author name(s), department and institution, course number and name, instructor name, and assignment due date. Professional papers also include an author note at the bottom.",
            Example = "Effects of Sleep Deprivation on Cognitive Performance\nJane A. Smith\nDepartment of Psychology, University of Example\nPSYC 301: Research Methods\nDr. Robert Johnson\nDecember 15, 2025",
            CounterExample = "Title page missing course information or author note for a professional paper"
        },

        // ── General ──
        new()
        {
            EntryId = "apa-g1", Category = "Formatting",
            Rule = "APA 7th endorses singular 'they' as a gender-neutral third-person pronoun. Use bias-free language for all demographic groups: specify age ranges rather than broad labels ('persons aged 65–80' not 'the elderly'), use person-first language ('person with schizophrenia' not 'schizophrenic'), and capitalize racial and ethnic group names.",
            Example = "Each participant completed their assigned task. The study included Asian American, Black, and Hispanic participants.",
            CounterExample = "Each participant completed his assigned task. The elderly subjects included schizophrenics and alcoholics."
        },
        new()
        {
            EntryId = "apa-g2", Category = "Formatting",
            Rule = "Spell out numbers below 10 and use numerals for 10 and above, with exceptions: always use numerals for numbers immediately preceding a unit of measurement (5 cm), statistical functions (a factor of 3), times and dates (2 hr, March 5), and for numbers in the same sentence when at least one is 10 or more. Always spell out numbers at the beginning of a sentence.",
            Example = "The five participants completed 12 trials over 3 hr.",
            CounterExample = "The 5 participants completed twelve trials over 3 hr."
        },
        new()
        {
            EntryId = "apa-g3", Category = "Formatting",
            Rule = "Use the Oxford comma (serial comma) before 'and' or 'or' in a list of three or more items. Use the em-dash (—) without spaces for emphasis or to set off parenthetical content, and the en-dash (–) for ranges of numbers or compound adjectives of equal weight.",
            Example = "Participants completed surveys, cognitive tasks, and interviews.\nSee pages 45–67.\nThe author–date citation system.",
            CounterExample = "Participants completed surveys, cognitive tasks and interviews."
        },
        new()
        {
            EntryId = "apa-g4", Category = "Formatting",
            Rule = "Use past tense for literature review ('Smith found') and for reporting results ('the analysis revealed'), present tense for conclusions and implications ('the results suggest'), and present perfect for ongoing past action ('researchers have studied'). Do not shift tenses arbitrarily within a paragraph.",
            Example = "Smith (2020) found that... These results suggest that... Researchers have investigated...",
            CounterExample = "Smith (2020) finds that... These results suggested that... (inconsistent tense usage)"
        }
    ];
}

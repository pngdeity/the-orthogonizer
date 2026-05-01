# The Orthogonizer — Architecture

## Pipeline Overview

```
[bytes] → Parse → Segment → [Style ‖ Tech ‖ Ref] → Synthesize → Human Gate → Annotate → [AnnotatedDocument]
```

Seven stages, mixing deterministic providers with LLM agents. The three review stages run in parallel via `Task.WhenAll`.

## Stage Details

### 1. Parse (`IDocumentParser`)

**Interface:** `Interfaces/IDocumentParser.cs`
**Implementation:** `Providers/Plaintext/PlaintextDocumentParser.cs`

- Input: `byte[]` content + document ID
- Output: `AcademicDocument` with full text, raw sections (regex-based heading detection), extracted citations
- Uses C# 14 `[GeneratedRegex]` for section heading pattern matching
- Citation extraction uses regex on inline references like `[1]` and parenthetical `(Author, Year)`

### 2. Segment (`ISectionSegmenter`)

**Interface:** `Interfaces/ISectionSegmenter.cs`
**Implementation:** `Providers/Plaintext/PlaintextSectionSegmenter.cs`

- Input: `AcademicDocument`
- `ExtractSections()` — Classifies each section into a `SectionType` enum (Abstract, Introduction, Methodology, Results, Discussion, Conclusion, RelatedWork, References, Appendix, Unknown) based on heading text
- `CreateBatches()` — Groups sections into token-aware batches respecting `MaxTokensPerLlmBatch` config. Uses character count / 4 as rough token estimate
- Output: `List<SectionBatch>`, each with ID, ordered sections, and batch position info

### 3. Parallel Review (LLM Agents)

Three `ChatClientAgent` instances run concurrently. Each processes batches sequentially within its own `AgentSession`.

#### 3a. Style Reviewer

**Agent name:** `"StyleReviewer"`
**Prompt class:** `Prompts/StyleReviewerPrompts.cs`
**Tools:**
- `StyleGuidelineSearchTool.CreateSearchFunction()` — searches style guideline repository
- `StyleGuidelineSearchTool.CreateGetEntryFunction()` — retrieves specific guideline entry

System prompt includes journal config (required sections, citation format, max pages). Batch formatter injects journal config into the user message.

**Output:** `List<StyleReviewFinding>` (JSON deserialized) — each with section ID, guideline entry ID, severity, description, suggested fix, affected text.

#### 3b. Technical Reviewer

**Agent name:** `"TechnicalReviewer"`
**Prompt class:** `Prompts/TechnicalReviewerPrompts.cs`
**Tools:** None (pure evaluation)

Evaluates across 7 categories defined in `TechnicalCategory` enum: Methodology, StatisticalValidity, Reproducibility, LogicalCoherence, Novelty, Clarity, EthicalCompliance.

**Output:** `List<TechnicalReviewFinding>` — each with section ID, category, severity, description, suggested fix, affected text.

#### 3c. Reference Reviewer

**Agent name:** `"ReferenceReviewer"`
**Prompt class:** `Prompts/ReferenceReviewerPrompts.cs`
**Tools:**
- `ReferenceValidationTool.CreateFunction()` — validates citation via `IReferenceValidator`

Citations are batched separately from sections (token-aware citation batching). Only runs if document has citations.

**Output:** `List<ReferenceReviewFinding>` — each with citation ID, severity, description, suggested fix, verification status.

### 4. Synthesize

**Agent name:** `"SynthesisAgent"`
**Prompt class:** `Prompts/SynthesisPrompts.cs`
**Tools:**
- `ConflictDetectionTool.CreateDetectConflictsFunction()` — finds overlapping findings via SectionId + text overlap
- `ConflictDetectionTool.CreateResolveFunction()` — resolves simple conflicts

Receives all three review results as a `SynthesisInput`. Deduplicates overlapping findings, assigns priorities, and resolves conflicts.

**Output:** `FeedbackPlan` — ordered list of `FeedbackItem`s with priority, severity, origin, and approval status. Includes summary statistics and conflict resolutions.

### 5. Human Gate

**Method:** `ReviewerOrchestrator.RunHumanGate()` (in `ReviewerOrchestrator.cs`)

- Checks severity using `SeverityOrder.IsAtLeast()` / `.IsBelow()` — explicit ordinal comparison that avoids enum-type bugs
- Auto-approves all findings below `AutoApproveBelowSeverity` threshold (configurable in `ReviewerConfig`)
- Currently auto-approves everything (no external HITL integration wired)
- Sets `FeedbackItem.IsApproved = true` on each item

### 6. Annotate (`IAnnotationEngine`)

**Interface:** `Interfaces/IAnnotationEngine.cs`
**Implementation:** `Providers/Plaintext/PlaintextAnnotationEngine.cs`

- Applies approved `FeedbackItem`s to `AcademicDocument` text
- Two annotation types: `MarginalComment` (inline note in the text) and `InlineCorrection` (replaces text)
- Output: `AnnotatedDocument` with modified bytes + list of applied `Annotation` objects

### 7. Serialize (`IDocumentSerializer`)

**Interface:** `Interfaces/IDocumentSerializer.cs`
**Implementation:** `Providers/Plaintext/PlaintextSerializer.cs`

- Registered in DI but **not called** by the current pipeline — `PlaintextAnnotationEngine` directly embeds annotations into text bytes
- Available for format-specific serialization (e.g., LaTeX → annotated LaTeX)

## Component Map

```
Program.cs (entry point)
├── ServiceCollection (manual DI, no HostBuilder)
│   ├── ReviewerConfig (singleton config)
│   ├── IDocumentParser → PlaintextDocumentParser
│   ├── ISectionSegmenter → PlaintextSectionSegmenter
│   ├── IAnnotationEngine → PlaintextAnnotationEngine
│   ├── IDocumentSerializer → PlaintextSerializer
│   ├── IStyleGuidelineRepository → StubStyleGuidelineRepository
│   ├── IReferenceValidator → StubReferenceValidator
│   ├── IChatClient → StubChatClient
│   ├── JournalStyleConfig (from JournalPresets.IEEE())
│   └── ReviewerOrchestrator
│
└── ReviewerOrchestrator.ReviewAsync(DocumentInput)
    ├── IDocumentParser.Parse()
    ├── ISectionSegmenter.ExtractSections() + CreateBatches()
    ├── Task.WhenAll(
    │   ├── BuildStyleAgent() → ChatClientAgent + PII middleware
    │   ├── BuildTechnicalAgent() → ChatClientAgent + PII middleware
    │   └── BuildReferenceAgent() → ChatClientAgent + PII middleware
    │   )
    ├── BuildSynthesisAgent() → ChatClientAgent + ConflictDetection tools
    ├── RunHumanGate() → sets IsApproved
    └── IAnnotationEngine.ApplyAnnotationsAsync()
```

## Data Flow

```
DocumentInput
  │
  ▼
AcademicDocument (FullText, Citations[])
  │
  ├─► Section[] (typed, offset-tracked)
  │     │
  │     ▼
  │   SectionBatch[] (batched by token estimates)
  │     │
  │     ├─► [StyleReviewFinding[]]
  │     ├─► [TechnicalReviewFinding[]]
  │     └─► [ReferenceReviewFinding[]]
  │           │
  │           ▼
  │         SynthesisInput
  │           │
  │           ▼
  │         FeedbackPlan (FeedbackItem[] with priorities)
  │           │
  │           ▼ (RunHumanGate)
  │         FeedbackPlan (IsApproved set on each item)
  │           │
  │           ▼
  └─────────► AnnotatedDocument (bytes + Annotation[])
```

## Key Models

| Model | File | Purpose |
|---|---|---|
| `DocumentInput` | `Models/DocumentModels.cs` | Raw bytes + metadata from caller |
| `AcademicDocument` | `Models/DocumentModels.cs` | Parsed document with sections, citations, figures, tables |
| `Section` / `SectionBatch` | `Models/DocumentModels.cs` | Typed sections with character offsets; batched for LLM context |
| `StyleReviewFinding` | `Models/ReviewModels.cs` | Style violation finding from LLM |
| `TechnicalReviewFinding` | `Models/ReviewModels.cs` | Technical quality finding from LLM |
| `ReferenceReviewFinding` | `Models/ReviewModels.cs` | Citation/reference issue from LLM |
| `FeedbackPlan` / `FeedbackItem` | `Models/FeedbackModels.cs` | Synthesized, prioritized plan with mutable `IsApproved` |
| `AnnotatedDocument` / `Annotation` | `Models/AnnotationModels.cs` | Final output with annotations applied |
| `ReviewerConfig` | `Config.cs` | Token limits, model names, severity thresholds, timeouts |

## FindingSeverity and SeverityOrder

`ReviewModels.cs:46-73` defines `FindingSeverity` enum and `SeverityOrder` static class with explicit ordinal methods:

```
Critical (0) > Major (1) > Minor (2) > Suggestion (3)
```

- `IsAtLeast(threshold)` — severity is *this level or worse* (lower ordinal = more severe)
- `IsBelow(threshold)` — severity is *less severe* (higher ordinal)

This avoids enum comparison bugs since ordinal position, not numeric cast, determines severity.

## PII Redaction Middleware

`Middleware/PiiRedactionMiddleware.cs` — `DelegatingAIAgent` that wraps any agent, redacting PII from input messages before passing to the inner agent, and unredacting on the way out.

- Requires `IPiiRedactor` implementation (not provided)
- Applied via extension method `AIAgent.UsePiiRedaction(redactor)`
- Currently **inactive** — `IPiiRedactor` is never registered in DI

If you register an `IPiiRedactor` implementation, the middleware uses `agent.AsBuilder().Use(inner => new PiiRedactingDelegatingAgent(inner, redactor)).Build()` to compose it.

## LLM Agent Build Pattern

Each agent is built in `ReviewerOrchestrator` via a private method:
1. Create `ChatClientAgent` with `IChatClient`, system instructions, name, description, and `AIFunction` tools
2. Optionally apply PII middleware if `IPiiRedactor` is available
3. Create session with `agent.CreateSessionAsync(ct)`
4. Call `agent.RunAsync(userMessage, session, cancellationToken: ct)`
5. Deserialize `response.Text` as JSON to the expected finding type

When replacing `StubChatClient` with a real OpenAI/Azure OpenAI client, the `ChatClientAgent` constructor, `CreateSessionAsync`, and `RunAsync` APIs remain the same — the `IChatClient` interface handles the LLM communication.

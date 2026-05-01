# The Orthogonizer

An AI-powered academic paper reviewer for grad students editing journal submissions. Uses Microsoft Agent Framework (`Microsoft.Agents.AI` v1.3.0) with four `ChatClientAgent` instances (Style, Technical, Reference, Synthesis) running a deterministic + LLM hybrid pipeline.

## Quick Start

```bash
# Build
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj

# Run (demo with hardcoded sample paper and stub LLM)
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

## What It Does

Accepts an academic paper as bytes, runs a multi-stage review pipeline, and returns an annotated document with marginal comments and inline corrections:

1. **Parse** — Extract text, sections, and citations from raw bytes
2. **Segment** — Classify sections and batch them for LLM context windows
3. **Review** — Three LLM agents run in parallel:
   - Style review (journal formatting guidelines)
   - Technical review (methodology, statistics, reproducibility, etc.)
   - Reference review (DOI verification, citation format)
4. **Synthesize** — Deduplicate, prioritize, and resolve conflicts across findings
5. **Human Gate** — Filter findings by severity; can halt for human review
6. **Annotate** — Apply approved findings to the document
7. **Serialize** — Return annotated bytes

## What Works

- All deterministic stages are implemented (**parse**, **segment**, **annotate**, **serialize**) with plaintext providers
- LLM agent scaffolding is complete: 4 agent classes with system prompts, AIFunction tools, and PII redaction middleware
- Pipeline orchestration (`ReviewerOrchestrator.ReviewAsync`) is fully wired
- Human gate severity comparison uses explicit ordinal methods (`IsAtLeast` / `IsBelow`) — no enum comparison bugs
- Conflict detection checks both `SectionId` and text overlap
- Zero hardcoded dependencies in providers — all constructor-injected

## What Doesn't Work (Yet)

| Gap | Details |
|---|---|
| **No real LLM backend** | `Program.cs` registers a `StubChatClient` that returns empty `"[]"` for every call. Agents produce zero findings. |
| **No real style guideline RAG** | `IStyleGuidelineRepository` is stubbed — returns one hardcoded entry |
| **No real reference validator** | `IReferenceValidator` is stubbed — always reports valid |
| **No LaTeX or DOCX providers** | `Providers/Latex/` directory exists but is empty. Only plaintext providers exist. |
| **No PII redaction implementation** | `IPiiRedactor` is defined but never registered in DI — the middleware is dormant |
| **Human gate does not actually halt** | `RunHumanGate()` auto-approves everything; no external HITL interaction is wired |
| **Sample paper is hardcoded** | `Program.cs` includes a demo paper as a string literal; no file I/O or CLI args |
| **No tests** | No test project or test files exist |

## Architecture

See [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) for full pipeline documentation, component map, and data flow.

## Warnings

- `OpenTelemetry.Api` 1.15.0 has known moderate vulnerability [GHSA-g94r-2vxg-569j](https://github.com/advisories/GHSA-g94r-2vxg-569j) (transitive dependency)
- Build produces warning CS8765 in `PiiRedactionMiddleware.cs:20` — nullability mismatch on overridden `session` parameter

## Environment

- .NET SDK 10.0.104 (C# 14)
- Nullable enabled, implicit usings enabled
- Microsoft Agent Framework v1.3.0

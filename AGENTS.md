# AGENTS.md — the-orthogonizer

Academic paper reviewer for grad students editing journal submissions. Built on Microsoft Agent Framework (`Microsoft.Agents.AI` v1.3.0) with four `ChatClientAgent` instances (Style, Technical, Reference, Synthesis) running a deterministic + LLM hybrid pipeline.

**Pipeline:** parse → segment → [style ‖ technical ‖ reference review] → synthesize → human filter gate → annotate → serialize

## Repo History

This project was extracted from a monorepo (`agents-examples`) that also contained a `legal-agent/` project. It is fully self-contained: no source code references, shared files, or project dependencies cross the extraction boundary. The `docs/handoffs/` directory contains the original design and implementation guides written during early development — they are historical design documents and may reflect an earlier state of the codebase. Some handoffs have been partially or fully implemented; verify against the current source tree before using them as task specs.

## Build & Run

```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

## Environment

- .NET SDK 10.0.104 (C# 14)
- Nullable enabled, implicit usings enabled
- NuGet packages cached at `~/.cache/NuGetPackages`

## Library Documentation (Read Before Changing Code)

| Library | Version | Docs |
|---|---|---|
| **Microsoft.Agents.AI** | 1.3.0 | [Agent Framework overview](https://learn.microsoft.com/en-us/agent-framework/overview/?pivots=programming-language-csharp) · [API reference](https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.ai?view=agent-framework-dotnet-latest) |
| **Microsoft.Agents.AI.Workflows** | 1.3.0 | [WorkflowBuilder](https://learn.microsoft.com/en-us/dotnet/api/microsoft.agents.ai.workflowbuilder?view=agent-framework-dotnet-latest) (aspirational — not used in current code) |
| **Microsoft.Agents.AI.OpenAI** | 1.3.0 | [OpenAI integration](https://learn.microsoft.com/en-us/agent-framework/get-started/openai/?pivots=programming-language-csharp) |
| **Microsoft.Extensions.AI** | (transitive) | [IChatClient](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.ichatclient) · [AIFunctionFactory](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.aifunctionfactory) · [API overview](https://learn.microsoft.com/en-us/dotnet/ai/ai-extensions) |
| **Microsoft.Extensions.DependencyInjection** | 10.0.7 | [DI overview](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection) · [API reference](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.dependencyinjection) |
| **.NET 10.0 SDK** | 10.0.104 | [What's new in .NET 10](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10) · [C# 14 features](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14) |

### Key MS AF v1.3.0 API Notes

- `ChatClientAgent(IChatClient, string instructions, string name, string description, IList<AITool> tools)` — instructions via constructor params
- `agent.RunAsync(string message, AgentSession session, ...)` — requires an `AgentSession` from `agent.CreateSessionAsync()`
- `agent.RunAsync<T>(string, session, JsonSerializerOptions, ...)` — typed response, avoids manual `JsonSerializer.Deserialize`
- `AIAgent.AsBuilder().Use(...)` — middleware composition
- `DelegatingAIAgent` — override `RunCoreAsync(IEnumerable<ChatMessage>, AgentSession, AgentRunOptions, CancellationToken)` → `Task<AgentResponse>`
- `WorkflowBuilder` exists but `WorkflowSession` is internal and `Workflow.RunAsync` was removed — the builder defines topology only; execution requires the Agent Framework host
- `IWorkflowContext.RequestHaltAsync()` — no parameters (for HITL)

## When Build Breaks (NuGet Restore)

Check NuGet package versions in `src/TheOrthogonizer/TheOrthogonizer.csproj`. Known version constraints:
- `Microsoft.Extensions.DependencyInjection` stable releases stop at `10.0.7` (no `10.5.0` exists on nuget.org)
- `Microsoft.Agents.AI` and related packages are at `1.3.0`

Do not change package versions without verifying they exist on nuget.org.

## Key File Map

| What | Where |
|---|---|
| Entry point | `src/TheOrthogonizer/Program.cs` |
| Pipeline orchestrator | `src/TheOrthogonizer/ReviewerOrchestrator.cs` |
| Config | `src/TheOrthogonizer/Config.cs` |
| All interfaces | `src/TheOrthogonizer/Interfaces/` |
| All models | `src/TheOrthogonizer/Models/` |
| Plaintext providers | `src/TheOrthogonizer/Providers/Plaintext/` |
| LaTeX providers | `src/TheOrthogonizer/Providers/Latex/` |
| LLM providers | `src/TheOrthogonizer/Providers/LLM/` |
| Style guideline providers | `src/TheOrthogonizer/Providers/StyleGuidelines/` |
| Human review providers | `src/TheOrthogonizer/Providers/HumanReview/` |
| LLM system prompts | `src/TheOrthogonizer/Prompts/` |
| AIFunction tools | `src/TheOrthogonizer/Tools/` |
| PII middleware | `src/TheOrthogonizer/Middleware/PiiRedactionMiddleware.cs` |

## Stub Components (Need Real Implementations)

| Type | File | What it does now |
|---|---|---|
| `StubChatClient` | `Program.cs:102-126` | Returns `"[]"` for every LLM call |
| `StubStyleGuidelineRepository` | `Program.cs:128-162` | Returns 1 hardcoded guideline entry |
| `StubReferenceValidator` | `Program.cs:164-178` | Always reports valid, hardcoded DOI |

All three are internal classes in `Program.cs`. When replacing:
- `StubChatClient` → Replace `IChatClient` DI registration with a real OpenAI/Azure OpenAI client
- `StubStyleGuidelineRepository` → Replace `IStyleGuidelineRepository` DI registration
- `StubReferenceValidator` → Replace `IReferenceValidator` DI registration

## Documentation Caveats

The `README.md` "What Doesn't Work (Yet)" table and some claims in `docs/` may be **out of date**. Several features marked as missing or stubbed have partial or full implementations in the source tree:

| Claim (stale) | Actual state |
|---|---|
| "No LaTeX providers" | `Providers/Latex/` contains `LatexDocumentParser`, `LatexSectionSegmenter`, `LatexAnnotationEngine`, `LatexSerializer`, `TexContentStore` |
| "No real LLM backend" | `Providers/LLM/` contains `ChatClientFactory` and `OpenAIChatClientProvider` (real OpenAI integration exists) |
| "No real style guideline RAG" | `Providers/StyleGuidelines/` contains `EmbeddedStyleGuidelineRepository` with embedded IEEE, ACM, APA guideline data |
| "Human gate does not halt" | `Providers/HumanReview/ConsoleHumanReviewCallback.cs` and `Interfaces/IHumanReviewCallback.cs` implement the HITL callback (may or may not be wired in DI) |

**Rule:** always verify claims in docs against the actual source tree. The `docs/handoffs/` directory is especially prone to staleness — it reflects design intent at the time of writing, not necessarily the current implementation.

## PII Redaction

`IPiiRedactor` is defined in `Middleware/PiiRedactionMiddleware.cs:54-58`. It is **never registered in DI**, so PII redaction middleware is effectively dormant.

To activate PII redaction:
1. Implement `IPiiRedactor` with `Redact(string)` and `Unredact(string)` methods
2. Register it in the `ServiceCollection` in `Program.cs`
3. The orchestrator's `_piiRedactor` parameter will receive it via constructor injection

## What NOT to Change

- `FeedbackItem.IsApproved` is a mutable `set` property — this is intentional for the human gate to toggle approval
- `SeverityOrder` ordinal methods (`IsAtLeast`, `IsBelow`) — these use explicit ordinal comparison to avoid enum-type bugs. Do not replace with direct enum comparisons.
- `PiiRedactionMiddleware` uses `DelegatingAIAgent` pattern with `agent.AsBuilder().Use(...).Build()` — this is the correct v1.3.0 middleware composition pattern

## Code Conventions

- C# 14 with nullable enabled, implicit usings enabled
- All models are `sealed record` with `required` properties and `{ get; init; }`
- All providers are `sealed class` implementing an interface from `Interfaces/`
- DI is manual `ServiceCollection` (no `HostBuilder`, no `appsettings.json`)
- LLM agents are built as local variables in private `Build*Agent()` methods, not registered in DI
- System prompts are `public const string` fields in static classes under `Prompts/`

## Pipeline Architecture

See `docs/ARCHITECTURE.md` for full pipeline stage details, component map, data flow diagram, and model descriptions.

## Known Warnings

- `OpenTelemetry.Api` 1.15.0 vulnerability [GHSA-g94r-2vxg-569j](https://github.com/advisories/GHSA-g94r-2vxg-569j) (transitive). Suppress with `<NoWarn>NU1902</NoWarn>` if acceptable.
- `PiiRedactionMiddleware.cs:20` — `CS8765`: nullability mismatch on overridden `session` parameter in `RunCoreAsync`. Harmless but should be fixed by matching base signature exactly.

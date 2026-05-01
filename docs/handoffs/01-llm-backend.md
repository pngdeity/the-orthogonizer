# Handoff: Real LLM Backend

## Status

The project currently uses `StubChatClient` (defined in `Program.cs:102-126`) which returns empty `"[]"` for every call. All 4 LLM agents (Style, Technical, Reference, Synthesis) produce zero findings. This handoff covers replacing it with a real `IChatClient`.

## Prerequisites for the AI Agent

Read these before writing any code:
- `docs/ARCHITECTURE.md` — pipeline overview, agent build pattern
- `docs/AGENTS.md` — build commands, conventions, library docs
- [Microsoft Agent Framework docs](https://learn.microsoft.com/en-us/agent-framework/overview/?pivots=programming-language-csharp)
- [MS AF OpenAI integration](https://learn.microsoft.com/en-us/agent-framework/get-started/openai/?pivots=programming-language-csharp)
- [Microsoft.Extensions.AI IChatClient API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.ai.ichatclient)
- The existing `src/TheOrthogonizer/ReviewerOrchestrator.cs` — agent build methods `BuildStyleAgent()`, `BuildTechnicalAgent()`, `BuildReferenceAgent()`, `BuildSynthesisAgent()`
- The existing `src/TheOrthogonizer/Program.cs` — DI registration and `StubChatClient`

## Implementation Options

### Option A: OpenAI Direct (zero new NuGet packages — already transitively referenced)

The project already references `Microsoft.Agents.AI.OpenAI` v1.3.0, which transitively pulls `Microsoft.Extensions.AI.OpenAI` v10.5.0 and the `OpenAI` SDK v2.10.0+. No package changes needed.

**Code to create IChatClient:**
```csharp
using Microsoft.Extensions.AI;
using OpenAI;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? throw new InvalidOperationException("OPENAI_API_KEY not set");
IChatClient client = new OpenAIClient(apiKey).GetChatClient("gpt-4o").AsIChatClient();
```

**Auth:** Set `OPENAI_API_KEY` env var.

### Option B: Azure OpenAI

Requires adding `Azure.AI.OpenAI` and optionally `Azure.Identity` packages.

```csharp
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Extensions.AI;

var client = new AzureOpenAIClient(
    new Uri("https://your-resource.openai.azure.com/"),
    new DefaultAzureCredential());
IChatClient chatClient = client.GetChatClient("gpt-4o").AsIChatClient();
```

**Auth:** Azure AD (`DefaultAzureCredential`) or API key (`AzureKeyCredential`).

### Option C: Ollama / Local Models

Requires adding `OllamaSharp` package. `OllamaApiClient` implements `IChatClient` natively.

```csharp
using OllamaSharp;
services.AddSingleton<IChatClient>(new OllamaApiClient(new Uri("http://localhost:11434"))
{
    SelectedModel = "llama3.3:70b"
});
```

**Model recommendations for JSON structured output:** `llama3.3:70b`, `mistral-large`, `qwen3.5:35b`, `phi4:14b`. Smaller models (<14B) may produce malformed JSON.

## What to Implement

### 1. Create `src/TheOrthogonizer/Providers/LLM/OpenAIChatClientFactory.cs` (or similar)

A static factory class that creates an `IChatClient` from env vars. Follow existing patterns in the codebase:
- Namespace: `TheOrthogonizer.Providers.LLM`
- Static class with a public static creation method
- No `new` in providers pattern (but a factory can use `new` internally)

```csharp
namespace TheOrthogonizer.Providers.LLM;

using Microsoft.Extensions.AI;
using OpenAI;

public static class ChatClientFactory
{
    public static IChatClient Create()
    {
        var provider = Environment.GetEnvironmentVariable("LLM_PROVIDER") ?? "openai";
        return provider.ToLowerInvariant() switch
        {
            "openai" => CreateOpenAI(),
            "ollama" => CreateOllama(),
            _ => throw new NotSupportedException($"LLM provider '{provider}' not supported")
        };
    }

    private static IChatClient CreateOpenAI()
    {
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            ?? throw new InvalidOperationException("OPENAI_API_KEY not set");
        var model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "gpt-4o";
        return new OpenAIClient(apiKey).GetChatClient(model).AsIChatClient();
    }

    private static IChatClient CreateOllama()
    {
        var endpoint = Environment.GetEnvironmentVariable("OLLAMA_ENDPOINT") ?? "http://localhost:11434";
        var model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "llama3.3:70b";
        return new OllamaApiClient(new Uri(endpoint)) { SelectedModel = model };
    }
}
```

### 2. Update `Program.cs` DI Registration

Replace this line (currently line 33):
```csharp
services.AddSingleton<IChatClient, StubChatClient>();
```

With:
```csharp
services.AddSingleton<IChatClient>(ChatClientFactory.Create());
```

### 3. Update `.csproj` (only if needed)

If using Ollama, add:
```xml
<PackageReference Include="OllamaSharp" Version="5.4.25" />
```

Verify the version exists on nuget.org before adding. For OpenAI direct: no changes needed.

### 4. Wire ChatOptions from ReviewerConfig

The `ReviewerOrchestrator` doesn't currently pass `ChatOptions` (temperature, max tokens) to the `ChatClientAgent`. The `ChatClientAgent` constructor accepts `IChatClient` only. To pass `ChatOptions`, use the `ChatClientBuilder` pattern:

```csharp
private ChatClientAgent BuildStyleAgent()
{
    var chatClient = _chatClient;
    // If you want per-agent temperature/token limits, wrap with ChatClientBuilder
    // But ChatClientAgent just uses IChatClient directly — options are per-request via agent.RunAsync
    
    // Options are set per-run, not per-agent construction.
    // The agent.RunAsync() call can pass options if needed, but currently
    // only passes message + session + ct. This is fine for v1.
    
    // ...
}
```

For now, the chat model's default behavior is adequate. The model name is already set in the factory. Temperature/max tokens can be passed via `ChatOptions` in a future enhancement.

## What NOT to Do

- Do NOT change the `ChatClientAgent` constructor calls in `ReviewerOrchestrator.cs` (lines 246-295). The constructor signature `ChatClientAgent(IChatClient, string instructions, string name, string description, IList<AITool> tools)` is correct for v1.3.0.
- Do NOT change `agent.CreateSessionAsync()` or `agent.RunAsync()` call patterns — they are the correct v1.3.0 API.
- Do NOT remove `StubChatClient` — keep it for testing/reference. Just change the DI registration.
- Do NOT add new NuGet packages without verifying they exist on nuget.org first.

## Verification

After implementation, the demo in `Program.Main()` should produce non-empty findings. The LLM agents will return JSON arrays of `StyleReviewFinding`, `TechnicalReviewFinding`, `ReferenceReviewFinding`, and a `FeedbackPlan`. The parsing is already implemented — if the LLM returns valid JSON, findings will appear.

Run:
```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

Expected: Non-zero annotation count printed to console. If the LLM returns invalid JSON, a `InvalidOperationException` will be thrown with the agent name.

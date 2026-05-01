# Handoff: Reference Validator

## Status

`IReferenceValidator` is stubbed in `Program.cs:164-178` as `StubReferenceValidator`. It always returns `Exists = true` with a hardcoded DOI. The Reference Reviewer agent calls `validate_reference` AIFunction to check citations, but gets no real validation. This handoff covers implementing real citation validation via academic APIs.

## Prerequisites for the AI Agent

Read these before writing any code:
- `docs/ARCHITECTURE.md` — Reference Reviewer section and data flow
- `docs/AGENTS.md` — build commands, conventions, library docs
- `src/TheOrthogonizer/Interfaces/IReferenceValidator.cs` — the single-method interface
- `src/TheOrthogonizer/Models/StyleGuidelineModels.cs` — `ReferenceValidationResult`, `CitationFormat`
- `src/TheOrthogonizer/Tools/ReferenceValidationTool.cs` — how the AIFunction wraps the validator
- `src/TheOrthogonizer/Models/DocumentModels.cs` — `CitationRef` (what gets passed as rawCitation)
- [Crossref REST API docs](https://api.crossref.org/swagger-ui.html)
- [OpenAlex API docs](https://docs.openalex.org/)

## Interface Contract

```csharp
public interface IReferenceValidator
{
    Task<ReferenceValidationResult> ValidateAsync(
        string rawCitation,
        CitationFormat expectedFormat,
        CancellationToken ct = default);
}
```

`ReferenceValidationResult` fields:
- `CitationId` — unique ID for this validation
- `Exists` — whether the reference was found
- `Doi` — resolved DOI if found
- `Title` — resolved title if found
- `Error` — error message if lookup failed

## Available APIs

### 1. Crossref REST API (recommended primary)

**Endpoint:** `https://api.crossref.org/works?query=<encoded terms>&rows=3`
**Auth:** None required. Add `mailto:you@example.com` header for better rate limits.
**Rate limit:** 50 req/s without token.
**Response includes:** DOI, title, authors, publication year, container title, score.

### 2. DOI.org Content Negotiation (fastest, most authoritative)

**Endpoint:** `https://doi.org/<doi>` with header `Accept: application/json`
**Auth:** None. No rate limit concerns.
**Use when:** A DOI is extractable from the raw citation string.

### 3. OpenAlex (best coverage, 250M+ works)

**Endpoint:** `https://api.openalex.org/works?search=<terms>&per_page=3`
**Auth:** API key recommended (free at openalex.org). Header: `mailto:you@example.com` or `Bearer <key>`.
**Rate limit:** 10-30 req/s with key.
**Response includes:** DOI, title, authors, year, cited_by_count, relevance_score.

## Implementation Strategy: Combined Approach

The recommended strategy chains multiple APIs for best results:

```
1. Extract DOI from rawCitation via regex
   ├── DOI found → Resolve via doi.org content negotiation (fast, authoritative)
   │   ├── Resolved → Return result
   │   └── Not found → Continue to step 2
   └── No DOI → Continue to step 2
2. Search Crossref API by title/terms
   ├── Found → Return result
   └── Not found → Continue to step 3
3. Search OpenAlex by title/terms
   ├── Found → Return result
   └── Not found → Return { Exists = false }
```

This strategy uses `HttpClient` + `System.Text.Json` — no NuGet packages needed beyond what's already in the SDK.

Optionally add `Microsoft.Extensions.Http.Resilience` for retry/rate-limit handling:
```xml
<PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="9.3.0" />
```

## What to Implement

### 1. Create `src/TheOrthogonizer/Providers/Reference/CrossrefReferenceValidator.cs`

Implement the combined approach. Structure:

```csharp
namespace TheOrthogonizer.Providers.Reference;

using System.Text.RegularExpressions;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

public sealed partial class CrossrefReferenceValidator : IReferenceValidator
{
    private readonly HttpClient _http;

    public CrossrefReferenceValidator(HttpClient http)
    {
        _http = http;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "TheOrthogonizer/1.0 (mailto:dev@example.com)");
    }

    public async Task<ReferenceValidationResult> ValidateAsync(
        string rawCitation, CitationFormat expectedFormat, CancellationToken ct = default)
    {
        // 1. Try DOI extraction + resolution
        var doi = ExtractDoi(rawCitation);
        if (doi != null)
        {
            var doiResult = await ResolveDoiAsync(doi, ct);
            if (doiResult is { Exists: true })
                return doiResult;
        }

        // 2. Try Crossref title search
        var crossrefResult = await SearchCrossrefAsync(rawCitation, ct);
        if (crossrefResult is { Exists: true })
            return crossrefResult;

        // 3. Try OpenAlex as fallback
        var openalexResult = await SearchOpenAlexAsync(rawCitation, ct);
        if (openalexResult is { Exists: true })
            return openalexResult;

        // 4. Not found
        return new ReferenceValidationResult
        {
            CitationId = GenerateId(),
            Exists = false,
            Error = "Reference not found in any academic database"
        };
    }

    [GeneratedRegex(@"10\.\d{4,}/[^\s""'\]]+")]
    private static partial Regex DoiRegex();

    private static string? ExtractDoi(string text)
    {
        var match = DoiRegex().Match(text);
        return match.Success ? match.Value.TrimEnd('.', ',', ';', ']') : null;
    }

    private async Task<ReferenceValidationResult?> ResolveDoiAsync(
        string doi, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, $"https://doi.org/{doi}");
            request.Headers.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content
                .ReadFromJsonAsync<System.Text.Json.JsonElement>(cancellationToken: ct);
            return new ReferenceValidationResult
            {
                CitationId = GenerateId(),
                Exists = true,
                Doi = doi,
                Title = json.TryGetProperty("title", out var t) ? t.GetString() : null
            };
        }
        catch { return null; }
    }

    private async Task<ReferenceValidationResult?> SearchCrossrefAsync(
        string terms, CancellationToken ct)
    {
        try
        {
            var encoded = Uri.EscapeDataString(terms);
            var url = $"https://api.crossref.org/works?query={encoded}&rows=3";
            var json = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>(
                url, cancellationToken: ct);
            if (!json.TryGetProperty("message", out var msg) ||
                !msg.TryGetProperty("items", out var items) ||
                items.GetArrayLength() == 0)
                return null;
            var item = items[0];
            return new ReferenceValidationResult
            {
                CitationId = GenerateId(),
                Exists = true,
                Doi = item.TryGetProperty("DOI", out var d) ? d.GetString() : null,
                Title = item.TryGetProperty("title", out var t) && t.GetArrayLength() > 0
                    ? t[0].GetString() : null
            };
        }
        catch { return null; }
    }

    private async Task<ReferenceValidationResult?> SearchOpenAlexAsync(
        string terms, CancellationToken ct)
    {
        try
        {
            var encoded = Uri.EscapeDataString(terms);
            var url = $"https://api.openalex.org/works?search={encoded}&per_page=3";
            var json = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>(
                url, cancellationToken: ct);
            if (!json.TryGetProperty("results", out var results) ||
                results.GetArrayLength() == 0)
                return null;
            var work = results[0];
            return new ReferenceValidationResult
            {
                CitationId = GenerateId(),
                Exists = true,
                Doi = work.TryGetProperty("doi", out var d) ? d.GetString()?
                    .Replace("https://doi.org/", "") : null,
                Title = work.TryGetProperty("title", out var t) ? t.GetString() : null
            };
        }
        catch { return null; }
    }

    private static string GenerateId() => $"ref-{Guid.NewGuid():N}"[..12];
}
```

### 2. Register `HttpClient` and Validator in `Program.cs`

```csharp
services.AddHttpClient<IReferenceValidator, CrossrefReferenceValidator>(client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "TheOrthogonizer/1.0 (mailto:dev@example.com)");
    client.Timeout = TimeSpan.FromSeconds(15);
});
```

Replace the stub registration (line 26):
```csharp
services.AddSingleton<IReferenceValidator, StubReferenceValidator>();
```

With:
```csharp
services.AddHttpClient<IReferenceValidator, CrossrefReferenceValidator>();
```

Note: Use `AddHttpClient` (from `Microsoft.Extensions.Http`) to get `HttpClient` with DI-managed lifecycle. This requires adding:
```xml
<PackageReference Include="Microsoft.Extensions.Http" Version="10.0.7" />
```

Or, simpler: register `HttpClient` as singleton and pass it to the constructor manually.

### 3. Add `Microsoft.Extensions.Http` if using `AddHttpClient`

```xml
<PackageReference Include="Microsoft.Extensions.Http" Version="10.0.7" />
```

Verify version exists on nuget.org.

### 4. Handle Rate Limiting (optional enhancement)

Add basic retry logic using `Microsoft.Extensions.Http.Resilience`:
```csharp
services.AddHttpClient<IReferenceValidator, CrossrefReferenceValidator>()
    .AddResilienceHandler("reference-validation", builder =>
    {
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential
        });
    });
```

## What NOT to Do

- Do NOT change `IReferenceValidator` interface
- Do NOT change `ReferenceValidationTool.cs` — it wraps the interface correctly
- Do NOT change `ReferenceValidationResult` model
- Do NOT hardcode API keys — use env vars or `HttpClient` default headers
- Do NOT make synchronous HTTP calls — all validation is async

## Conventions to Follow

- Namespace: `TheOrthogonizer.Providers.Reference`
- Class: `sealed class` implementing `IReferenceValidator`
- `HttpClient` injected via constructor (follows `IHttpClientFactory` pattern if using `AddHttpClient`, or manual DI if simpler)
- All exception handling should be graceful — return `Exists = false` on any API failure
- Use `System.Text.Json` for JSON parsing (already referenced)

## Verification

After implementation, run the demo. The Reference Reviewer agent should call `validate_reference` and receive real validation results. With the demo paper (which has no citations extracted), the reference review will return empty findings — this is correct behavior.

To test with citations, add a citation to the sample paper text (e.g., `[1] Vaswani, A. et al. "Attention Is All You Need." NeurIPS 2017.`).

```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

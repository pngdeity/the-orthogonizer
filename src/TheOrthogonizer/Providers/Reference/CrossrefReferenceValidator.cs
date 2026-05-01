namespace TheOrthogonizer.Providers.Reference;

using System.Net.Http.Json;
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

    [GeneratedRegex(@"10\.\d{4,}/[^\s""'\]\)\}>⟨⟩]+")]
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
                HttpMethod.Get, $"https://doi.org/{Uri.EscapeDataString(doi)}");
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
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"DOI resolution failed: {ex.Message}"); return null; }
    }

    private async Task<ReferenceValidationResult?> SearchCrossrefAsync(
        string terms, CancellationToken ct)
    {
        try
        {
            var encoded = Uri.EscapeDataString(terms);
            var url = $"https://api.crossref.org/works?query={encoded}&rows=3&mailto=dev@example.com";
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
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Crossref search failed: {ex.Message}"); return null; }
    }

    private async Task<ReferenceValidationResult?> SearchOpenAlexAsync(
        string terms, CancellationToken ct)
    {
        try
        {
            var encoded = Uri.EscapeDataString(terms);
            var url = $"https://api.openalex.org/works?search={encoded}&per_page=3";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("mailto", "dev@example.com");
            var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null;
            var json = await response.Content
                .ReadFromJsonAsync<System.Text.Json.JsonElement>(cancellationToken: ct);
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
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"OpenAlex search failed: {ex.Message}"); return null; }
    }

    private static string GenerateId() => $"ref-{Guid.NewGuid():N}"[..12];
}

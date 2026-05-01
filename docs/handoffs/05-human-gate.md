# Handoff: Human-in-the-Loop Gate

## Status

`ReviewerOrchestrator.RunHumanGate()` at `ReviewerOrchestrator.cs:172-189` auto-approves **all** findings unconditionally. The method checks severity via `SeverityOrder.IsAtLeast()` (correct ordinal comparison), but then sets `IsApproved = true` on every item regardless. This handoff covers implementing actual human review that blocks the pipeline until the user decides.

## Prerequisites for the AI Agent

Read these before writing any code:
- `docs/ARCHITECTURE.md` — Human Gate stage section and data flow after synthesis
- `docs/AGENTS.md` — build commands, conventions, library docs
- `src/TheOrthogonizer/ReviewerOrchestrator.cs:172-189` — current `RunHumanGate()` implementation
- `src/TheOrthogonizer/Models/FeedbackModels.cs` — `FeedbackPlan`, `FeedbackItem` (note: `IsApproved` is mutable `set`)
- `src/TheOrthogonizer/Models/ReviewModels.cs:46-73` — `FindingSeverity` and `SeverityOrder`
- `src/TheOrthogonizer/Config.cs` — `ReviewerConfig` (especially `AutoApproveBelowSeverity` and `HumanReviewTimeoutSeconds`)

## Design Decisions

### What "Halting" Means

The pipeline currently runs synchronously in `ReviewAsync()`:
```
Parse → Segment → Parallel Review → Synthesize → Human Gate → Annotate
```

A real human gate must **pause** between Synthesize and Annotate until the human approves, rejects, or modifies each finding above a severity threshold.

### Recommended Approach: Callback Interface + Console Implementation

Use an **interface-based callback** so the caller can provide any implementation (console, file-based, web, test).

**Pattern:**
1. Define `IHumanReviewCallback` interface
2. Make it an optional parameter in `ReviewerOrchestrator` constructor (like `IPiiRedactor?`)
3. Implement a `ConsoleHumanReviewCallback` as the default for CLI usage
4. Register in DI in `Program.cs`

## What to Implement

### 1. Create `src/TheOrthogonizer/Interfaces/IHumanReviewCallback.cs`

```csharp
namespace TheOrthogonizer.Interfaces;

using TheOrthogonizer.Models;

public interface IHumanReviewCallback
{
    /// <summary>
    /// Called for each finding that requires human review.
    /// Returns the decision: approve, reject, or skip.
    /// </summary>
    Task<HumanReviewDecision> OnReviewFindingAsync(
        FeedbackItem item,
        CancellationToken ct = default);

    /// <summary>
    /// Called before the first finding is presented.
    /// Returns false to skip all reviews (auto-approve everything).
    /// </summary>
    Task<bool> BeginReviewAsync(
        FeedbackPlan plan,
        CancellationToken ct = default);

    /// <summary>
    /// Called after all findings are reviewed.
    /// </summary>
    Task EndReviewAsync(
        FeedbackPlan plan,
        CancellationToken ct = default);
}

public enum HumanReviewDecision
{
    Approve,
    Reject,
    Skip,
    RequestRewrite  // reject and ask LLM to retry
}
```

### 2. Create `src/TheOrthogonizer/Providers/HumanReview/ConsoleHumanReviewCallback.cs`

```csharp
namespace TheOrthogonizer.Providers.HumanReview;

using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

public sealed class ConsoleHumanReviewCallback : IHumanReviewCallback
{
    public Task<bool> BeginReviewAsync(FeedbackPlan plan, CancellationToken ct)
    {
        var total = plan.Findings.Count;
        var critical = plan.Findings.Count(f => f.Severity.IsAtLeast(FindingSeverity.Critical));
        var major = plan.Findings.Count(f => f.Severity == FindingSeverity.Major);

        Console.WriteLine($"\n=== Human Review ===");
        Console.WriteLine($"Total findings: {total}");
        Console.WriteLine($"  Critical: {critical}");
        Console.WriteLine($"  Major: {major}");
        Console.WriteLine($"  Minor/Suggestion: {total - critical - major}");

        if (total == 0)
        {
            Console.WriteLine("No findings to review.");
            return Task.FromResult(false);
        }

        Console.Write("Begin review? (y/n): ");
        var response = Console.ReadLine()?.Trim().ToLowerInvariant();
        return Task.FromResult(response == "y" || response == "yes");
    }

    public Task<HumanReviewDecision> OnReviewFindingAsync(
        FeedbackItem item, CancellationToken ct)
    {
        Console.WriteLine($"\n--- Finding {item.FeedbackId} ---");
        Console.WriteLine($"Severity: {item.Severity}");
        Console.WriteLine($"Type: {item.Type}");
        Console.WriteLine($"Origin: {item.Origin}");
        Console.WriteLine($"Section: {item.SectionId}");
        Console.WriteLine($"Priority: {item.Priority}");
        Console.WriteLine($"\n{item.Description}");

        if (!string.IsNullOrWhiteSpace(item.SuggestedFix))
            Console.WriteLine($"\nSuggested fix: {item.SuggestedFix}");

        if (!string.IsNullOrWhiteSpace(item.AffectedText))
            Console.WriteLine($"\nAffected text: \"{item.AffectedText}\"");

        Console.Write("\n(a)pprove  (r)eject  (s)kip  (q)uit? ");

        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            var decision = key.KeyChar.ToString().ToLowerInvariant() switch
            {
                "a" => HumanReviewDecision.Approve,
                "r" => HumanReviewDecision.Reject,
                "s" => HumanReviewDecision.Skip,
                "q" => throw new OperationCanceledException("User quit review"),
                _ => (HumanReviewDecision?)null
            };
            if (decision.HasValue)
            {
                Console.WriteLine(decision.Value.ToString());
                return Task.FromResult(decision.Value);
            }
        }
    }

    public Task EndReviewAsync(FeedbackPlan plan, CancellationToken ct)
    {
        var approved = plan.Findings.Count(f => f.IsApproved);
        var rejected = plan.Findings.Count(f => !f.IsApproved);
        Console.WriteLine($"\nReview complete. {approved} approved, {rejected} rejected.");
        return Task.CompletedTask;
    }
}
```

### 3. Modify `ReviewerOrchestrator.cs`

Add `IHumanReviewCallback?` to the constructor (like `IPiiRedactor?`):

```csharp
private readonly IHumanReviewCallback? _humanReviewCallback;

public ReviewerOrchestrator(
    ReviewerConfig config,
    IDocumentParser documentParser,
    ISectionSegmenter sectionSegmenter,
    IAnnotationEngine annotationEngine,
    IStyleGuidelineRepository styleGuidelineRepo,
    IReferenceValidator referenceValidator,
    IChatClient chatClient,
    JournalStyleConfig journalConfig,
    IPiiRedactor? piiRedactor = null,
    IHumanReviewCallback? humanReviewCallback = null)  // ← add this
{
    // ... existing assignments ...
    _humanReviewCallback = humanReviewCallback;
}
```

Replace the `RunHumanGate` method:

```csharp
private async Task<FeedbackPlan> RunHumanGateAsync(FeedbackPlan plan, CancellationToken ct)
{
    // Auto-approve findings below the configured threshold
    var threshold = _config.AutoApproveBelowSeverity;
    foreach (var f in plan.Findings)
    {
        if (f.Severity.IsAtLeast(threshold))
            f.IsApproved = true;
    }

    // If all findings are auto-approved below threshold, skip review
    var requiresReview = plan.Findings
        .Where(f => f.Severity.IsBelow(threshold))
        .ToList();

    if (requiresReview.Count == 0)
        return plan;

    // If no callback, auto-approve everything (backward compatible)
    if (_humanReviewCallback == null)
    {
        foreach (var f in requiresReview)
            f.IsApproved = true;
        return plan;
    }

    // Begin review
    var shouldReview = await _humanReviewCallback.BeginReviewAsync(plan, ct);
    if (!shouldReview)
    {
        foreach (var f in requiresReview)
            f.IsApproved = true;
        return plan;
    }

    // Review each finding
    foreach (var f in requiresReview)
    {
        var decision = await _humanReviewCallback.OnReviewFindingAsync(f, ct);
        f.IsApproved = decision == HumanReviewDecision.Approve;
    }

    await _humanReviewCallback.EndReviewAsync(plan, ct);
    return plan;
}
```

Update `ReviewAsync` to call the async version and propagate the cancellation token:

```csharp
var approvedPlan = await RunHumanGateAsync(plan, ct);
```

### 4. Update `Program.cs` DI Registration

Register the console callback (line ~33):

```csharp
// Optional: register human review callback
services.AddSingleton<IHumanReviewCallback, ConsoleHumanReviewCallback>();
```

If no callback is registered (the `IHumanReviewCallback?` parameter defaults to `null`), the orchestrator auto-approves everything — backward compatible.

## Behavior Summary

| Config / State | Behavior |
|---|---|
| No `IHumanReviewCallback` registered | Auto-approve everything (current behavior, backward compatible) |
| Callback registered, all findings below threshold | Auto-approve, skip review |
| Callback registered, user says "n" to review | Auto-approve, skip review |
| Callback registered, user says "y" | Present each finding, user decides approve/reject/skip |
| User presses "q" during review | `OperationCanceledException`, pipeline stops |

## What NOT to Do

- Do NOT remove the ordinal severity comparison (`IsAtLeast`/`IsBelow`) — it's correct
- Do NOT change `FeedbackItem.IsApproved` from `set` to `init` — it must be mutable for the human gate
- Do NOT make `IHumanReviewCallback` required — keep it optional for backward compatibility
- Do NOT change the pipeline signature — `ReviewAsync` still returns `Task<AnnotatedDocument>`
- Do NOT add ASP.NET or web UI dependencies — this is a CLI tool

## Conventions to Follow

- Namespace for interface: `TheOrthogonizer.Interfaces` (with other interfaces)
- Namespace for implementation: `TheOrthogonizer.Providers.HumanReview`
- Class: `sealed class` implementing `IHumanReviewCallback`
- Use `Task.FromResult` for synchronous implementations
- Optional dependencies use nullable reference types (`?`) with `= null` default
- Follow the same optional dependency pattern as `IPiiRedactor?`

## Verification

Run with the callback registered. With the current stub LLM (returns `"[]"`), there will be zero findings and the human gate will skip. With a real LLM backend, findings above the configured threshold will be presented for review.

```bash
dotnet build src/TheOrthogonizer/TheOrthogonizer.csproj
dotnet run --project src/TheOrthogonizer/TheOrthogonizer.csproj
```

Expected output with stub LLM:
```
=== Human Review ===
Total findings: 0
No findings to review.
```

With real LLM, you'll see findings presented with (a)pprove/(r)eject/(s)kip options.

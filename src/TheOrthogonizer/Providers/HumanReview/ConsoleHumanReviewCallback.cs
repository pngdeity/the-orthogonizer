namespace TheOrthogonizer.Providers.HumanReview;

using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

public sealed class ConsoleHumanReviewCallback : IHumanReviewCallback
{
    private readonly ReviewerConfig _config;

    private int _approveCount;
    private int _rejectCount;
    private int _skipCount;
    private int _rewriteCount;

    public ConsoleHumanReviewCallback(ReviewerConfig config)
    {
        _config = config;
    }

    public Task<bool> BeginReviewAsync(FeedbackPlan plan, CancellationToken ct)
    {
        _approveCount = 0;
        _rejectCount = 0;
        _skipCount = 0;
        _rewriteCount = 0;

        if (Console.IsInputRedirected)
        {
            Console.WriteLine("Non-interactive mode — auto-approving all findings.");
            return Task.FromResult(false);
        }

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

    public async Task<HumanReviewDecision> OnReviewFindingAsync(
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

        Console.Write("\n(a)pprove  (r)eject  (s)kip  (x)request-rewrite  (q)uit? ");

        CancellationToken effectiveCt = ct;
        CancellationTokenSource? timeoutCts = null;
        CancellationTokenSource? linkedCts = null;

        if (_config.HumanReviewTimeoutSeconds is { } timeoutSecs && timeoutSecs > 0)
        {
            timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSecs));
            linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                ct, timeoutCts.Token);
            effectiveCt = linkedCts.Token;
        }

        try
        {
            while (true)
            {
                effectiveCt.ThrowIfCancellationRequested();

                var key = Console.ReadKey(intercept: true);
                var decision = key.KeyChar.ToString().ToLowerInvariant() switch
                {
                    "a" => HumanReviewDecision.Approve,
                    "r" => HumanReviewDecision.Reject,
                    "s" => HumanReviewDecision.Skip,
                    "x" => HumanReviewDecision.RequestRewrite,
                    "q" => throw new OperationCanceledException("User quit review"),
                    _ => (HumanReviewDecision?)null
                };
                if (decision.HasValue)
                {
                    Console.WriteLine(decision.Value.ToString());
                    IncrementDecision(decision.Value);
                    return decision.Value;
                }
            }
        }
        catch (OperationCanceledException) when (
            timeoutCts?.IsCancellationRequested == true &&
            !ct.IsCancellationRequested)
        {
            Console.WriteLine("\nTimeout — auto-skipping");
            _skipCount++;
            return HumanReviewDecision.Skip;
        }
        finally
        {
            linkedCts?.Dispose();
            timeoutCts?.Dispose();
        }
    }

    public Task EndReviewAsync(FeedbackPlan plan, CancellationToken ct)
    {
        Console.WriteLine(
            $"\nReview complete. " +
            $"{_approveCount} approved, {_rejectCount} rejected, " +
            $"{_skipCount} skipped.");
        if (_rewriteCount > 0)
            Console.WriteLine($"{_rewriteCount} findings marked for rewrite.");
        return Task.CompletedTask;
    }

    private void IncrementDecision(HumanReviewDecision decision)
    {
        switch (decision)
        {
            case HumanReviewDecision.Approve:
                _approveCount++;
                break;
            case HumanReviewDecision.Reject:
                _rejectCount++;
                break;
            case HumanReviewDecision.Skip:
                _skipCount++;
                break;
            case HumanReviewDecision.RequestRewrite:
                _rewriteCount++;
                break;
        }
    }
}

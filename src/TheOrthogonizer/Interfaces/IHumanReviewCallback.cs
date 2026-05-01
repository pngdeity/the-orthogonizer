namespace TheOrthogonizer.Interfaces;

using TheOrthogonizer.Models;

public interface IHumanReviewCallback
{
    Task<HumanReviewDecision> OnReviewFindingAsync(
        FeedbackItem item,
        CancellationToken ct = default);

    Task<bool> BeginReviewAsync(
        FeedbackPlan plan,
        CancellationToken ct = default);

    Task EndReviewAsync(
        FeedbackPlan plan,
        CancellationToken ct = default);
}

public enum HumanReviewDecision
{
    Approve,
    Reject,
    Skip,
    RequestRewrite
}

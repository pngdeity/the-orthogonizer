using TheOrthogonizer.Models;
using Microsoft.Extensions.AI;

namespace TheOrthogonizer.Tools;

public static class ConflictDetectionTool
{
    public static AIFunction CreateDetectConflictsFunction()
    {
        return AIFunctionFactory.Create(
            (List<FeedbackItem> items) =>
            {
                var groups = items
                    .GroupBy(e => e.SectionId)
                    .SelectMany(g =>
                    {
                        var conflicts = new List<ConflictGroup>();
                        var sorted = g.OrderBy(e => e.Priority).ToList();

                        for (int i = 0; i < sorted.Count; i++)
                        {
                            for (int j = i + 1; j < sorted.Count; j++)
                            {
                                var a = sorted[i];
                                var b = sorted[j];

                                var sameSection = a.SectionId == b.SectionId;
                                var sameFix = a.SuggestedFix != null
                                    && a.SuggestedFix == b.SuggestedFix;
                                var sameText = a.AffectedText != null
                                    && a.AffectedText == b.AffectedText;

                                if (sameSection && (sameFix || sameText))
                                {
                                    conflicts.Add(new ConflictGroup(
                                        ConflictId: Guid.NewGuid().ToString(),
                                        Items: [a, b],
                                        OverlapType: sameFix ? "Duplicate" : "Overlapping"));
                                }
                            }
                        }

                        return conflicts;
                    })
                    .ToList();

                return Task.FromResult(groups);
            },
            name: "detect_conflicts",
            description: "Detects overlapping or duplicate findings that target the " +
                         "same section with similar recommendations.");
    }

    public static AIFunction CreateResolveFunction()
    {
        return AIFunctionFactory.Create(
            (FeedbackItem itemA, FeedbackItem itemB) =>
            {
                var sameFix = itemA.SuggestedFix != null
                    && itemA.SuggestedFix == itemB.SuggestedFix;

                if (sameFix)
                {
                    return Task.FromResult(itemA with
                    {
                        SourceIds = [..itemA.SourceIds, ..itemB.SourceIds],
                        Origin = FeedbackOrigin.Multiple
                    });
                }

                var winner = itemA.Severity.IsAtLeast(itemB.Severity)
                    ? itemA : itemB;

                return Task.FromResult(winner with
                {
                    SourceIds = [..itemA.SourceIds, ..itemB.SourceIds],
                    Origin = FeedbackOrigin.Multiple
                });
            },
            name: "resolve_simple_conflict",
            description: "Resolves overlapping findings by merging duplicates " +
                         "or selecting the more severe assessment.");
    }
}

public sealed record ConflictGroup(
    string ConflictId,
    List<FeedbackItem> Items,
    string OverlapType);

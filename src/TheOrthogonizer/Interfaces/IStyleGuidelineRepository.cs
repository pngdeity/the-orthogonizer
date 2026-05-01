using TheOrthogonizer.Models;

namespace TheOrthogonizer.Interfaces;

public interface IStyleGuidelineRepository
{
    Task<List<StyleGuidelineEntry>> SearchAsync(
        string query,
        int topK = 5,
        CancellationToken ct = default);

    Task<StyleGuidelineEntry?> GetEntryAsync(
        string entryId,
        CancellationToken ct = default);

    Task<JournalStyleConfig> GetJournalConfigAsync(
        string journalId,
        CancellationToken ct = default);
}

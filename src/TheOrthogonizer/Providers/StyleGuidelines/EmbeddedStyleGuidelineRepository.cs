using Lucene.Net.Analysis.Standard;
using Lucene.Net.Index;
using Lucene.Net.QueryParsers.Classic;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Lucene.Net.Util;
using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.StyleGuidelines;

public sealed class EmbeddedStyleGuidelineRepository : IStyleGuidelineRepository
{
    private readonly RAMDirectory _indexDirectory = new();
    private readonly StandardAnalyzer _analyzer = new(LuceneVersion.LUCENE_48);
    private readonly Dictionary<string, StyleGuidelineEntry> _entries = [];
    private readonly Dictionary<string, JournalStyleConfig> _journalConfigs;

    public EmbeddedStyleGuidelineRepository(
        IEnumerable<StyleGuidelineEntry> entries,
        Dictionary<string, JournalStyleConfig> journalConfigs)
    {
        _journalConfigs = journalConfigs ?? [];
        var config = new IndexWriterConfig(LuceneVersion.LUCENE_48, _analyzer);
        using var writer = new IndexWriter(_indexDirectory, config);
        foreach (var entry in entries)
        {
            if (entry.Rule is null || entry.Category is null || entry.EntryId is null)
                continue;

            _entries[entry.EntryId] = entry;
            var doc = new Lucene.Net.Documents.Document
            {
                new Lucene.Net.Documents.StringField("entryId", entry.EntryId, Lucene.Net.Documents.Field.Store.YES),
                new Lucene.Net.Documents.TextField("rule", entry.Rule, Lucene.Net.Documents.Field.Store.YES),
                new Lucene.Net.Documents.TextField("category", entry.Category, Lucene.Net.Documents.Field.Store.YES)
            };
            writer.AddDocument(doc);
        }
        writer.Commit();
    }

    public Task<List<StyleGuidelineEntry>> SearchAsync(
        string query, int topK = 5, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(query))
            return Task.FromResult(new List<StyleGuidelineEntry>());

        using var reader = DirectoryReader.Open(_indexDirectory);
        var searcher = new IndexSearcher(reader);
        var parser = new MultiFieldQueryParser(
            LuceneVersion.LUCENE_48, ["rule", "category"], _analyzer);
        var escaped = QueryParserBase.Escape(query);
        var hits = searcher.Search(parser.Parse(escaped), topK);
        var results = hits.ScoreDocs.Select(hit =>
        {
            var doc = searcher.Doc(hit.Doc);
            var entry = _entries[doc.Get("entryId")];
            return entry with { EmbeddingScore = hit.Score };
        }).ToList();
        return Task.FromResult(results);
    }

    public Task<StyleGuidelineEntry?> GetEntryAsync(
        string entryId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _entries.TryGetValue(entryId, out var entry);
        return Task.FromResult(entry);
    }

    public Task<JournalStyleConfig> GetJournalConfigAsync(
        string journalId, CancellationToken ct = default)
    {
        if (_journalConfigs.TryGetValue(journalId.ToLowerInvariant(), out var config))
            return Task.FromResult(config);

        var prefix = journalId.ToLowerInvariant();
        foreach (var kvp in _journalConfigs)
        {
            if (journalId.StartsWith(kvp.Key, StringComparison.OrdinalIgnoreCase))
                return Task.FromResult(kvp.Value);

            var entryPrefix = $"{kvp.Key}-";
            if (prefix.StartsWith(entryPrefix, StringComparison.OrdinalIgnoreCase))
                return Task.FromResult(kvp.Value);
        }

        throw new InvalidOperationException(
            $"No journal config found for journalId '{journalId}'. Registered configs: {string.Join(", ", _journalConfigs.Keys)}");
    }
}

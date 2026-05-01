using System.Collections.Concurrent;

namespace TheOrthogonizer.Providers.Latex;

internal static class TexContentStore
{
    private static readonly ConcurrentDictionary<string, byte[]> Cache = new();

    public static void Store(string documentId, byte[] content) => Cache[documentId] = content;

    public static byte[]? Retrieve(string documentId) =>
        Cache.TryGetValue(documentId, out var content) ? content : null;

    public static void Clear(string documentId) => Cache.TryRemove(documentId, out _);
}

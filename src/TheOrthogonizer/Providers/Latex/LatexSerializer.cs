using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Latex;

public sealed class LatexSerializer : IDocumentSerializer
{
    public byte[] Serialize(AnnotatedDocument document)
    {
        return document.DocumentBytes;
    }
}

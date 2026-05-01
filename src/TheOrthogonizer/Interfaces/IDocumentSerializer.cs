using TheOrthogonizer.Models;

namespace TheOrthogonizer.Interfaces;

public interface IDocumentSerializer
{
    byte[] Serialize(AnnotatedDocument document);
}

using TheOrthogonizer.Models;

namespace TheOrthogonizer.Interfaces;

public interface IDocumentParser
{
    AcademicDocument Parse(byte[] content, string documentId);
}

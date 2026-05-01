using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;

namespace TheOrthogonizer.Providers.Plaintext;

public sealed class PlaintextSerializer : IDocumentSerializer
{
    public byte[] Serialize(AnnotatedDocument document)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(document.DocumentBytes.Length > 0
            ? System.Text.Encoding.UTF8.GetString(document.DocumentBytes)
            : "");
        sb.AppendLine();
        sb.AppendLine("--- Annotations ---");
        foreach (var a in document.Annotations)
        {
            sb.AppendLine($"  [{a.Type}] {a.SectionId}: {a.Text}");
        }
        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }
}

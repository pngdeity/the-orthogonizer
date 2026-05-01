using TheOrthogonizer.Models;

namespace TheOrthogonizer.Interfaces;

public interface ISectionSegmenter
{
    List<Section> ExtractSections(AcademicDocument document);

    List<SectionBatch> CreateBatches(
        List<Section> sections,
        int maxTokensPerBatch);
}

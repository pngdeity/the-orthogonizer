using TheOrthogonizer.Models;

namespace TheOrthogonizer.Interfaces;

public interface IAnnotationEngine
{
    Task<AnnotatedDocument> ApplyAnnotationsAsync(
        AcademicDocument document,
        FeedbackPlan plan,
        CancellationToken ct = default);
}

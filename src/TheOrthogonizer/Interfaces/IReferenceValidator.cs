using TheOrthogonizer.Models;

namespace TheOrthogonizer.Interfaces;

public interface IReferenceValidator
{
    Task<ReferenceValidationResult> ValidateAsync(
        string rawCitation,
        CitationFormat expectedFormat,
        CancellationToken ct = default);
}

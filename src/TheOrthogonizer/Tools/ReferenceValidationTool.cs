using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;
using Microsoft.Extensions.AI;

namespace TheOrthogonizer.Tools;

public static class ReferenceValidationTool
{
    public static AIFunction CreateFunction(IReferenceValidator validator, CitationFormat format)
    {
        return AIFunctionFactory.Create(
            async (string rawCitation) =>
            {
                return await validator.ValidateAsync(rawCitation, format);
            },
            name: "validate_reference",
            description: "Validates a reference by attempting to resolve it via DOI " +
                         "lookup or title search. Returns whether the reference exists " +
                         "and its verified metadata.");
    }
}

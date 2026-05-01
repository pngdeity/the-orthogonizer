using TheOrthogonizer.Interfaces;
using TheOrthogonizer.Models;
using Microsoft.Extensions.AI;

namespace TheOrthogonizer.Tools;

public static class StyleGuidelineSearchTool
{
    public static AIFunction CreateSearchFunction(IStyleGuidelineRepository repository)
    {
        return AIFunctionFactory.Create(
            async (string query) =>
            {
                return await repository.SearchAsync(query);
            },
            name: "search_style_guideline",
            description: "Searches the journal style guideline repository for rules " +
                         "matching the query. Returns entries ranked by relevance.");
    }

    public static AIFunction CreateGetEntryFunction(IStyleGuidelineRepository repository)
    {
        return AIFunctionFactory.Create(
            async (string entryId) =>
            {
                return await repository.GetEntryAsync(entryId);
            },
            name: "get_style_guideline_entry",
            description: "Gets the full text of a specific style guideline entry " +
                         "including the rule, example, and counter-example.");
    }
}

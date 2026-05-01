namespace TheOrthogonizer.Providers.LLM;

using Microsoft.Extensions.AI;
using OpenAI;

public static class OpenAIChatClientProvider
{
    public static IChatClient Create()
    {
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("OPENAI_API_KEY not set or empty");
        var model = Environment.GetEnvironmentVariable("LLM_MODEL") ?? "gpt-4o";
        return new OpenAIClient(apiKey).GetChatClient(model).AsIChatClient();
    }
}

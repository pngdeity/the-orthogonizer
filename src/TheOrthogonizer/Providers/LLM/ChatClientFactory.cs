namespace TheOrthogonizer.Providers.LLM;

using Microsoft.Extensions.AI;

public static class ChatClientFactory
{
    public static IChatClient Create()
    {
        var provider = Environment.GetEnvironmentVariable("LLM_PROVIDER") ?? "openai";
        return provider.ToLowerInvariant() switch
        {
            "openai" => OpenAIChatClientProvider.Create(),
            "ollama" => CreateOllama(),
            _ => throw new NotSupportedException($"LLM provider '{provider}' not supported")
        };
    }

    private static IChatClient CreateOllama()
    {
        throw new NotSupportedException(
            "Ollama support requires the OllamaSharp v5.4.25 NuGet package. " +
            "Add '<PackageReference Include=\"OllamaSharp\" Version=\"5.4.25\" />' to TheOrthogonizer.csproj, " +
            "then replace this method body with: " +
            "var endpoint = Environment.GetEnvironmentVariable(\"OLLAMA_ENDPOINT\") ?? \"http://localhost:11434\"; " +
            "var model = Environment.GetEnvironmentVariable(\"LLM_MODEL\") ?? \"llama3.3:70b\"; " +
            "return new OllamaSharp.OllamaApiClient(new Uri(endpoint)) { SelectedModel = model };");
    }
}

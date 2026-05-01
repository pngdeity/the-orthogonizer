using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace TheOrthogonizer.Middleware;

public static class PiiRedactionMiddleware
{
    public static AIAgent UsePiiRedaction(this AIAgent agent, IPiiRedactor redactor)
    {
        return agent.AsBuilder()
            .Use(inner => new PiiRedactingDelegatingAgent(inner, redactor))
            .Build();
    }

    private sealed class PiiRedactingDelegatingAgent(
        AIAgent inner,
        IPiiRedactor redactor
    ) : DelegatingAIAgent(inner)
    {
        protected override async Task<AgentResponse> RunCoreAsync(
            IEnumerable<ChatMessage> messages,
            AgentSession session,
            AgentRunOptions? options,
            CancellationToken ct)
        {
            var redactedMessages = messages.Select(m =>
                new ChatMessage(m.Role, m.Contents.Select(c =>
                    c is TextContent tc
                        ? new TextContent(redactor.Redact(tc.Text))
                        : c
                ).ToList())
            ).ToList();

            var response = await base.RunCoreAsync(
                redactedMessages, session, options, ct);

            var unredactedMessages = response.Messages.Select(m =>
                new ChatMessage(m.Role, m.Contents.Select(c =>
                    c is TextContent tc
                        ? new TextContent(redactor.Unredact(tc.Text))
                        : c
                ).ToList())
            ).ToList();

            return new AgentResponse(unredactedMessages)
            {
                ResponseId = response.ResponseId,
                FinishReason = response.FinishReason,
            };
        }
    }
}

public interface IPiiRedactor
{
    string Redact(string text);
    string Unredact(string text);
}

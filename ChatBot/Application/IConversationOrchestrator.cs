namespace ChatBot.Application;

public interface IConversationOrchestrator
{
    Task HandleIncomingMessageAsync(IncomingUserMessage message, CancellationToken cancellationToken = default);
}

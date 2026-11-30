using ChatBot.Domain;

namespace ChatBot.Application;

public interface IConversationRepository
{
    /// <summary>
    /// Devuelve el estado de conversación del número dado, o crea uno nuevo en
    /// EsperandoMenuPrincipal si todavía no existe.
    /// </summary>
    Task<ConversationEntity> GetOrCreateAsync(string phoneNumber, CancellationToken cancellationToken = default);

    Task SaveAsync(ConversationEntity conversation, CancellationToken cancellationToken = default);
}

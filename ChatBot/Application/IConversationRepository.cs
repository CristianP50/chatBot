using ChatBot.Domain;

namespace ChatBot.Application;

public interface IConversationRepository
{
    /// <summary>
    /// Devuelve el estado de conversación del usuario dado (identificado por su user_id /
    /// BSUID de Meta), o crea uno nuevo en EsperandoMenuPrincipal si todavía no existe.
    /// </summary>
    /// <param name="userId">user_id (BSUID) del contacto, estable aunque cambie de número.</param>
    /// <param name="numeroTelefono">wa_id si Meta lo envió en este mensaje; solo informativo.</param>
    Task<ConversationEntity> GetOrCreateAsync(string userId, string? numeroTelefono = null, CancellationToken cancellationToken = default);

    Task SaveAsync(ConversationEntity conversation, CancellationToken cancellationToken = default);
}

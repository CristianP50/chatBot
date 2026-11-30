namespace ChatBot.Application;

public interface IProcessedMessageRepository
{
    /// <summary>
    /// Intenta marcar un wamid como procesado. Devuelve false si ya existía (mensaje
    /// duplicado reenviado por Meta), true si quedó marcado por primera vez.
    /// </summary>
    /// <param name="userId">user_id (BSUID) del remitente del mensaje.</param>
    Task<bool> TryMarkAsProcessedAsync(string userId, string messageId, CancellationToken cancellationToken = default);
}

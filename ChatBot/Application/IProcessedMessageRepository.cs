namespace ChatBot.Application;

public interface IProcessedMessageRepository
{
    /// <summary>
    /// Intenta marcar un wamid como procesado. Devuelve false si ya existía (mensaje
    /// duplicado reenviado por Meta), true si quedó marcado por primera vez.
    /// </summary>
    Task<bool> TryMarkAsProcessedAsync(string phoneNumber, string messageId, CancellationToken cancellationToken = default);
}

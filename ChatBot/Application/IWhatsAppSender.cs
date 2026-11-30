namespace ChatBot.Application;

/// <summary>
/// Envío de mensajes salientes por el número central. Siempre dirige al destinatario por
/// su user_id (BSUID), nunca por número de teléfono (ver CLAUDE.md, "Identidad del usuario").
/// </summary>
public interface IWhatsAppSender
{
    Task SendTextMessageAsync(string recipientUserId, string text, CancellationToken cancellationToken = default);

    Task SendInteractiveListAsync(string recipientUserId, InteractiveListMessage list, CancellationToken cancellationToken = default);
}

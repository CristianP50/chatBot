namespace ChatBot.Application;

/// <summary>
/// Envío de mensajes salientes por el número central. Dirige siempre al destinatario por su
/// user_id (BSUID, ver CLAUDE.md "Identidad del usuario"); <paramref name="recipientPhoneNumber"/>
/// es opcional y se añade además como "to" cuando se conoce, porque el allow-list de números
/// de prueba de Meta solo valida ese campo (con "recipient" únicamente responde 131030 aunque
/// el número esté permitido).
/// </summary>
public interface IWhatsAppSender
{
    Task SendTextMessageAsync(string recipientUserId, string? recipientPhoneNumber, string text, CancellationToken cancellationToken = default);

    Task SendInteractiveListAsync(string recipientUserId, string? recipientPhoneNumber, InteractiveListMessage list, CancellationToken cancellationToken = default);

    Task SendCtaUrlMessageAsync(string recipientUserId, string? recipientPhoneNumber, CtaUrlMessage message, CancellationToken cancellationToken = default);
}

namespace ChatBot.Infrastructure.WhatsApp;

/// <summary>
/// Falla al enviar un mensaje vía Graph API. Se captura en el webhook (Etapa 4) para
/// loguear en App Insights sin dejar de responder 200 a Meta.
/// </summary>
public class WhatsAppSendException : Exception
{
    public int HttpStatusCode { get; }
    public int? MetaErrorCode { get; }
    public string? FbtraceId { get; }

    public WhatsAppSendException(string message, int httpStatusCode, int? metaErrorCode, string? fbtraceId)
        : base(message)
    {
        HttpStatusCode = httpStatusCode;
        MetaErrorCode = metaErrorCode;
        FbtraceId = fbtraceId;
    }
}

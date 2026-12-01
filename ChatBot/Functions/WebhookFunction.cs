using System.Net;
using System.Text.Json;
using ChatBot.Application;
using ChatBot.Infrastructure.WhatsApp;
using ChatBot.Infrastructure.WhatsApp.Dtos.Inbound;
using ChatBot.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChatBot.Functions;

/// <summary>
/// Único punto de entrada HTTP del bot: verificación del webhook (GET) y recepción de
/// eventos de Meta (POST). Traduce el payload crudo a IncomingUserMessage y delega toda
/// decisión de negocio al orquestador (Etapa 3); esta clase no conoce estados de conversación.
/// </summary>
public class WebhookFunction
{
    private const string SignatureHeader = "X-Hub-Signature-256";

    private readonly IWebhookSignatureValidator _signatureValidator;
    private readonly IProcessedMessageRepository _processedMessages;
    private readonly IConversationOrchestrator _orchestrator;
    private readonly IOptionsMonitor<WhatsAppOptions> _options;
    private readonly ILogger<WebhookFunction> _logger;

    public WebhookFunction(
        IWebhookSignatureValidator signatureValidator,
        IProcessedMessageRepository processedMessages,
        IConversationOrchestrator orchestrator,
        IOptionsMonitor<WhatsAppOptions> options,
        ILogger<WebhookFunction> logger)
    {
        _signatureValidator = signatureValidator;
        _processedMessages = processedMessages;
        _orchestrator = orchestrator;
        _options = options;
        _logger = logger;
    }

    [Function("WebhookVerify")]
    public IActionResult Verify(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "webhook")] HttpRequest req)
    {
        var mode = req.Query["hub.mode"].ToString();
        var token = req.Query["hub.verify_token"].ToString();
        var challenge = req.Query["hub.challenge"].ToString();

        if (mode == "subscribe" &&
            !string.IsNullOrEmpty(token) &&
            string.Equals(token, _options.CurrentValue.VerifyToken, StringComparison.Ordinal))
        {
            return new ContentResult
            {
                Content = challenge,
                ContentType = "text/plain",
                StatusCode = (int)HttpStatusCode.OK,
            };
        }

        _logger.LogWarning("Verificación de webhook rechazada: hub.mode='{Mode}', token no coincide.", mode);
        return new StatusCodeResult((int)HttpStatusCode.Forbidden);
    }

    [Function("WebhookReceive")]
    public async Task<IActionResult> Receive(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "webhook")] HttpRequest req,
        CancellationToken cancellationToken)
    {
        using var bodyBuffer = new MemoryStream();
        await req.Body.CopyToAsync(bodyBuffer, cancellationToken).ConfigureAwait(false);
        var rawBody = bodyBuffer.ToArray();

        var signatureHeader = req.Headers[SignatureHeader].ToString();
        if (!_signatureValidator.IsValid(rawBody, signatureHeader))
        {
            _logger.LogWarning("Firma de webhook inválida ({Header}); se descarta la solicitud sin procesar.", SignatureHeader);
            return new StatusCodeResult((int)HttpStatusCode.Unauthorized);
        }

        // A partir de aquí la firma ya es válida: siempre se responde 200 a Meta, incluso si
        // algo falla al procesar o al enviar la respuesta (se loguea, no se reintenta).
        WhatsAppWebhookPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<WhatsAppWebhookPayload>(rawBody);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "No se pudo deserializar el payload del webhook.");
            return new OkResult();
        }

        foreach (var message in ExtractMessages(payload))
        {
            await ProcessMessageAsync(message, cancellationToken).ConfigureAwait(false);
        }

        return new OkResult();
    }

    private static IEnumerable<WhatsAppMessage> ExtractMessages(WhatsAppWebhookPayload? payload)
    {
        if (payload is null)
        {
            yield break;
        }

        foreach (var entry in payload.Entry)
        {
            foreach (var change in entry.Changes)
            {
                // Si "messages" viene vacío/ausente, el "value" solo trae "statuses"
                // (confirmaciones de entrega/lectura): no son solicitudes del usuario, se ignoran.
                if (change.Value?.Messages is not { Count: > 0 } messages)
                {
                    continue;
                }

                foreach (var message in messages)
                {
                    yield return message;
                }
            }
        }
    }

    private async Task ProcessMessageAsync(WhatsAppMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(message.FromUserId))
        {
            _logger.LogError("Mensaje {MessageId} sin from_user_id (BSUID); no se puede procesar.", message.Id);
            return;
        }

        if (string.IsNullOrEmpty(message.Id))
        {
            _logger.LogError("Mensaje de {UserId} sin id (wamid); no se puede garantizar idempotencia.", message.FromUserId);
            return;
        }

        var isNewMessage = await _processedMessages
            .TryMarkAsProcessedAsync(message.FromUserId, message.Id, cancellationToken)
            .ConfigureAwait(false);
        if (!isNewMessage)
        {
            _logger.LogInformation(
                "Mensaje {MessageId} de {UserId} ya procesado; se ignora (reenvío/retry de Meta).",
                message.Id, message.FromUserId);
            return;
        }

        var incoming = new IncomingUserMessage(
            UserId: message.FromUserId,
            PhoneNumber: message.From,
            Text: message.Type == "text" ? message.Text?.Body : null,
            SelectedOptionId: message.Type == "interactive"
                ? message.Interactive?.ListReply?.Id ?? message.Interactive?.ButtonReply?.Id
                : null);

        try
        {
            await _orchestrator.HandleIncomingMessageAsync(incoming, cancellationToken).ConfigureAwait(false);
        }
        catch (WhatsAppSendException ex)
        {
            _logger.LogError(
                ex,
                "Falló el envío de WhatsApp a {UserId} (HTTP {HttpStatusCode}, error Meta {MetaErrorCode}, fbtrace_id {FbtraceId}); no se reintenta.",
                message.FromUserId, ex.HttpStatusCode, ex.MetaErrorCode, ex.FbtraceId);
        }
    }
}

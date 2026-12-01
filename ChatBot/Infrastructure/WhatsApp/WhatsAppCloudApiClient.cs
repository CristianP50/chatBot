using System.Net.Http.Json;
using ChatBot.Application;
using ChatBot.Infrastructure.WhatsApp.Dtos.Outbound;
using ChatBot.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChatBot.Infrastructure.WhatsApp;

/// <summary>
/// Envía mensajes por Graph API usando el número central. El HttpClient inyectado ya
/// trae BaseAddress y el header Authorization configurados (ver Program.cs).
/// </summary>
public class WhatsAppCloudApiClient : IWhatsAppSender
{
    private readonly HttpClient _httpClient;
    private readonly IOptionsMonitor<WhatsAppOptions> _options;
    private readonly ILogger<WhatsAppCloudApiClient> _logger;

    public WhatsAppCloudApiClient(HttpClient httpClient, IOptionsMonitor<WhatsAppOptions> options, ILogger<WhatsAppCloudApiClient> logger)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public async Task SendTextMessageAsync(string recipientUserId, string? recipientPhoneNumber, string text, CancellationToken cancellationToken = default)
    {
        var request = new SendTextMessageRequest
        {
            To = string.IsNullOrEmpty(recipientPhoneNumber) ? null : recipientPhoneNumber,
            Recipient = recipientUserId,
            Text = new SendTextBody { Body = text }
        };

        await PostMessageAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task SendInteractiveListAsync(string recipientUserId, string? recipientPhoneNumber, InteractiveListMessage list, CancellationToken cancellationToken = default)
    {
        var request = new SendInteractiveListRequest
        {
            To = string.IsNullOrEmpty(recipientPhoneNumber) ? null : recipientPhoneNumber,
            Recipient = recipientUserId,
            Interactive = new InteractivePayload
            {
                Body = new InteractiveBody { Text = list.BodyText },
                Action = new InteractiveAction
                {
                    Button = list.ButtonText,
                    Sections = list.Sections.Select(section => new InteractiveSection
                    {
                        Title = section.Title,
                        Rows = section.Rows.Select(row => new InteractiveRow
                        {
                            Id = row.Id,
                            Title = row.Title,
                            Description = row.Description
                        }).ToList()
                    }).ToList()
                }
            }
        };

        await PostMessageAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public async Task SendCtaUrlMessageAsync(string recipientUserId, string? recipientPhoneNumber, CtaUrlMessage message, CancellationToken cancellationToken = default)
    {
        var request = new SendCtaUrlRequest
        {
            To = string.IsNullOrEmpty(recipientPhoneNumber) ? null : recipientPhoneNumber,
            Recipient = recipientUserId,
            Interactive = new CtaUrlPayload
            {
                Body = new CtaUrlBody { Text = message.BodyText },
                Action = new CtaUrlAction
                {
                    Parameters = new CtaUrlActionParameters
                    {
                        DisplayText = message.DisplayText,
                        Url = message.Url,
                    },
                },
            },
        };

        await PostMessageAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task PostMessageAsync<TRequest>(TRequest request, CancellationToken cancellationToken)
    {
        var phoneNumberId = _options.CurrentValue.PhoneNumberId;
        var response = await _httpClient.PostAsJsonAsync($"{phoneNumberId}/messages", request, cancellationToken)
            .ConfigureAwait(false);

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var errorBody = await response.Content.ReadFromJsonAsync<WhatsAppErrorResponse>(cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        _logger.LogError(
            "Graph API rechazó el envío de mensaje. Status={StatusCode} Codigo={ErrorCode} Mensaje={ErrorMessage} FbTraceId={FbTraceId}",
            (int)response.StatusCode, errorBody?.Error?.Code, errorBody?.Error?.Message, errorBody?.Error?.FbtraceId);

        throw new WhatsAppSendException(
            errorBody?.Error?.Message ?? "Error desconocido al enviar el mensaje por WhatsApp Cloud API.",
            (int)response.StatusCode,
            errorBody?.Error?.Code,
            errorBody?.Error?.FbtraceId);
    }
}

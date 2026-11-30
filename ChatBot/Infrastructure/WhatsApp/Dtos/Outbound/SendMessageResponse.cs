using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Outbound;

public class SendMessageResponse
{
    [JsonPropertyName("messaging_product")]
    public string? MessagingProduct { get; set; }

    [JsonPropertyName("contacts")]
    public List<SendMessageResponseContact>? Contacts { get; set; }

    [JsonPropertyName("messages")]
    public List<SendMessageResponseMessage>? Messages { get; set; }
}

public class SendMessageResponseContact
{
    [JsonPropertyName("input")]
    public string? Input { get; set; }

    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }

    [JsonPropertyName("wa_id")]
    public string? WaId { get; set; }
}

public class SendMessageResponseMessage
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }
}

/// <summary>Forma del cuerpo que devuelve Graph API cuando el envío falla (HTTP no-2xx).</summary>
public class WhatsAppErrorResponse
{
    [JsonPropertyName("error")]
    public WhatsAppErrorDetail? Error { get; set; }
}

public class WhatsAppErrorDetail
{
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("code")]
    public int? Code { get; set; }

    [JsonPropertyName("error_subcode")]
    public int? ErrorSubcode { get; set; }

    [JsonPropertyName("fbtrace_id")]
    public string? FbtraceId { get; set; }
}

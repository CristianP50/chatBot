using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Outbound;

/// <summary>
/// Cuerpo del POST a /{phone-number-id}/messages para un mensaje de texto. Se envía por
/// "recipient" (BSUID) en vez de "to" (teléfono); el campo "to" se omite siempre.
/// </summary>
public class SendTextMessageRequest
{
    [JsonPropertyName("messaging_product")]
    public string MessagingProduct { get; set; } = "whatsapp";

    [JsonPropertyName("recipient_type")]
    public string RecipientType { get; set; } = "individual";

    [JsonPropertyName("recipient")]
    public string Recipient { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("text")]
    public SendTextBody Text { get; set; } = new();
}

public class SendTextBody
{
    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;
}

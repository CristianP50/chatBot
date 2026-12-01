using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Outbound;

/// <summary>
/// Cuerpo del POST a /{phone-number-id}/messages para un mensaje de texto. Se envía siempre
/// por "recipient" (BSUID); "to" (teléfono) se incluye además cuando se conoce, porque el
/// allow-list de números de prueba de Meta valida contra "to" y no contra "recipient"
/// (confirmado empíricamente: con solo "recipient" devuelve 131030 "not in allowed list"
/// aunque el número sí esté permitido). "to" se omite cuando no se conoce el teléfono
/// (usuario con username de WhatsApp, ver CLAUDE.md).
/// </summary>
public class SendTextMessageRequest
{
    [JsonPropertyName("messaging_product")]
    public string MessagingProduct { get; set; } = "whatsapp";

    [JsonPropertyName("recipient_type")]
    public string RecipientType { get; set; } = "individual";

    [JsonPropertyName("to")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? To { get; set; }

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

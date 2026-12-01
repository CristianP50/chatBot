using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Outbound;

/// <summary>
/// Cuerpo del POST a /{phone-number-id}/messages para un mensaje interactivo de tipo
/// "cta_url" (botón con ícono de enlace). Igual que los demás: "recipient" (BSUID) siempre,
/// "to" (teléfono) además cuando se conoce (ver SendTextMessageRequest para el motivo).
/// </summary>
public class SendCtaUrlRequest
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
    public string Type { get; set; } = "interactive";

    [JsonPropertyName("interactive")]
    public CtaUrlPayload Interactive { get; set; } = new();
}

public class CtaUrlPayload
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "cta_url";

    [JsonPropertyName("body")]
    public CtaUrlBody Body { get; set; } = new();

    [JsonPropertyName("action")]
    public CtaUrlAction Action { get; set; } = new();
}

public class CtaUrlBody
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public class CtaUrlAction
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "cta_url";

    [JsonPropertyName("parameters")]
    public CtaUrlActionParameters Parameters { get; set; } = new();
}

public class CtaUrlActionParameters
{
    [JsonPropertyName("display_text")]
    public string DisplayText { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}

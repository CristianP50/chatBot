using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Outbound;

/// <summary>
/// Cuerpo del POST a /{phone-number-id}/messages para un mensaje interactivo de tipo
/// lista (hasta 10 filas por sección). Igual que el de texto: "recipient" (BSUID) siempre,
/// "to" (teléfono) además cuando se conoce (ver SendTextMessageRequest para el motivo).
/// </summary>
public class SendInteractiveListRequest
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
    public InteractivePayload Interactive { get; set; } = new();
}

public class InteractivePayload
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "list";

    [JsonPropertyName("body")]
    public InteractiveBody Body { get; set; } = new();

    [JsonPropertyName("action")]
    public InteractiveAction Action { get; set; } = new();
}

public class InteractiveBody
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public class InteractiveAction
{
    [JsonPropertyName("button")]
    public string Button { get; set; } = string.Empty;

    [JsonPropertyName("sections")]
    public List<InteractiveSection> Sections { get; set; } = [];
}

public class InteractiveSection
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("rows")]
    public List<InteractiveRow> Rows { get; set; } = [];
}

public class InteractiveRow
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

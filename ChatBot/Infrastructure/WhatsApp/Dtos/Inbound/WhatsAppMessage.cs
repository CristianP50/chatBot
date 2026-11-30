using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Inbound;

public class WhatsAppMessage
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>Número de teléfono del remitente. Puede faltar (ver WhatsAppContact.WaId).</summary>
    [JsonPropertyName("from")]
    public string? From { get; set; }

    /// <summary>Business-Scoped User ID del remitente: siempre presente.</summary>
    [JsonPropertyName("from_user_id")]
    public string? FromUserId { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    /// <summary>"text", "interactive", "button", etc.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("text")]
    public WhatsAppTextBody? Text { get; set; }

    [JsonPropertyName("interactive")]
    public WhatsAppInteractiveReply? Interactive { get; set; }
}

public class WhatsAppTextBody
{
    [JsonPropertyName("body")]
    public string? Body { get; set; }
}

public class WhatsAppInteractiveReply
{
    /// <summary>"list_reply" o "button_reply".</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("list_reply")]
    public WhatsAppReplySelection? ListReply { get; set; }

    [JsonPropertyName("button_reply")]
    public WhatsAppReplySelection? ButtonReply { get; set; }
}

public class WhatsAppReplySelection
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

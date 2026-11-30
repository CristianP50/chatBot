using System.Text.Json.Serialization;

namespace ChatBot.Infrastructure.WhatsApp.Dtos.Inbound;

public class WhatsAppWebhookPayload
{
    [JsonPropertyName("object")]
    public string? Object { get; set; }

    [JsonPropertyName("entry")]
    public List<WhatsAppEntry> Entry { get; set; } = [];
}

public class WhatsAppEntry
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("changes")]
    public List<WhatsAppChange> Changes { get; set; } = [];
}

public class WhatsAppChange
{
    [JsonPropertyName("value")]
    public WhatsAppChangeValue? Value { get; set; }

    [JsonPropertyName("field")]
    public string? Field { get; set; }
}

public class WhatsAppChangeValue
{
    [JsonPropertyName("messaging_product")]
    public string? MessagingProduct { get; set; }

    [JsonPropertyName("metadata")]
    public WhatsAppMetadata? Metadata { get; set; }

    [JsonPropertyName("contacts")]
    public List<WhatsAppContact>? Contacts { get; set; }

    /// <summary>
    /// Mensajes entrantes del copropietario. Ausente cuando el "value" solo trae
    /// confirmaciones de entrega/lectura (<see cref="Statuses"/>).
    /// </summary>
    [JsonPropertyName("messages")]
    public List<WhatsAppMessage>? Messages { get; set; }

    /// <summary>
    /// Confirmaciones de entrega/lectura de mensajes que nosotros enviamos. No representan
    /// una solicitud del copropietario: se ignoran en el orquestador de conversación.
    /// </summary>
    [JsonPropertyName("statuses")]
    public List<WhatsAppStatus>? Statuses { get; set; }
}

public class WhatsAppMetadata
{
    [JsonPropertyName("display_phone_number")]
    public string? DisplayPhoneNumber { get; set; }

    [JsonPropertyName("phone_number_id")]
    public string? PhoneNumberId { get; set; }
}

public class WhatsAppContact
{
    [JsonPropertyName("profile")]
    public WhatsAppProfile? Profile { get; set; }

    /// <summary>Número de teléfono. Puede faltar si el contacto usa username de WhatsApp.</summary>
    [JsonPropertyName("wa_id")]
    public string? WaId { get; set; }

    /// <summary>Business-Scoped User ID: identificador estable, siempre presente.</summary>
    [JsonPropertyName("user_id")]
    public string? UserId { get; set; }
}

public class WhatsAppProfile
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }
}

public class WhatsAppStatus
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    [JsonPropertyName("recipient_id")]
    public string? RecipientId { get; set; }

    [JsonPropertyName("recipient_user_id")]
    public string? RecipientUserId { get; set; }
}

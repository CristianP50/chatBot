using Azure;
using Azure.Data.Tables;

namespace ChatBot.Domain;

/// <summary>
/// Estado de la conversación de un copropietario. Una sola fila por usuario (RowKey fijo)
/// para que la consulta del estado actual sea siempre un point read.
///
/// PartitionKey = user_id (Business-Scoped User ID / BSUID de Meta), NO el número de
/// teléfono: desde 2026 el wa_id puede faltar en el webhook (usernames de WhatsApp) y
/// cambia si el usuario cambia de número, mientras que el user_id es el identificador
/// estable que Meta recomienda para esto. Ver docs/whatsapp-user-identity.md.
/// </summary>
public class ConversationEntity : ITableEntity
{
    public const string FixedRowKey = "STATE";

    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = FixedRowKey;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string Estado { get; set; } = nameof(ConversationState.EsperandoMenuPrincipal);
    public string? DepartamentoSeleccionado { get; set; }
    public string? OpcionSeleccionada { get; set; }
    public DateTimeOffset? UltimaInteraccionUtc { get; set; }

    /// <summary>
    /// wa_id (número de teléfono) si Meta lo envió en ese mensaje. Puramente informativo
    /// para soporte/diagnóstico: nunca se usa como clave ni para enviar mensajes.
    /// </summary>
    public string? NumeroTelefono { get; set; }
}

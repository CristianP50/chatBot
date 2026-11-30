using Azure;
using Azure.Data.Tables;

namespace ChatBot.Domain;

/// <summary>
/// Marca de deduplicación de un mensaje entrante de Meta. La inserción (no lectura+escritura)
/// es el mecanismo de idempotencia: si el wamid ya existe, el Add falla con 409.
/// PartitionKey = user_id (BSUID) del remitente, no el número de teléfono (ver ConversationEntity).
/// </summary>
public class ProcessedMessageEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public DateTimeOffset ProcesadoEnUtc { get; set; }
}

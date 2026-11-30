using Azure;
using Azure.Data.Tables;

namespace ChatBot.Domain;

/// <summary>
/// Estado de la conversación de un copropietario. Una sola fila por número de WhatsApp
/// (RowKey fijo) para que la consulta del estado actual sea siempre un point read.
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
}

using Azure;
using Azure.Data.Tables;

namespace ChatBot.Domain;

/// <summary>
/// Fila de primer nivel del menú principal. PartitionKey fijo: la tabla es un catálogo
/// pequeño pensado para escanearse completo al construir el menú.
/// </summary>
public class DepartmentEntity : ITableEntity
{
    public const string FixedPartitionKey = "Departamento";

    public string PartitionKey { get; set; } = FixedPartitionKey;
    public string RowKey { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Si es false (ej. "Reportar pagos"), no hay submenú: se responde directamente
    /// con <see cref="MensajeDirecto"/> sin generar enlace de redirección.
    /// </summary>
    public bool TieneSubmenu { get; set; } = true;
    public string? MensajeDirecto { get; set; }
}

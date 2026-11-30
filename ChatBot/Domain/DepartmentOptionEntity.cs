using Azure;
using Azure.Data.Tables;

namespace ChatBot.Domain;

/// <summary>
/// Opción de submenú de un departamento. PartitionKey = id del departamento, para que
/// "traer todas las opciones de Facturación" sea una sola consulta de partición.
/// </summary>
public class DepartmentOptionEntity : ITableEntity
{
    public string PartitionKey { get; set; } = string.Empty;
    public string RowKey { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public string Etiqueta { get; set; } = string.Empty;
    public string NumeroAsesora { get; set; } = string.Empty;
    public string PlantillaMensaje { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}

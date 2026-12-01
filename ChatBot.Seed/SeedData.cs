using ChatBot.Domain;

namespace ChatBot.Seed;

/// <summary>
/// Guion real de menú (datos de prueba: todas las asesoras apuntan al número de Cristian
/// mientras se asignan los números definitivos de cada asesora).
/// </summary>
internal static class SeedData
{
    private const string AsesorCristianNumero = "573112258040";

    public static IReadOnlyList<DepartmentEntity> Departments { get; } =
    [
        new DepartmentEntity
        {
            RowKey = "Facturacion",
            Nombre = "Facturación",
            Orden = 1,
            TieneSubmenu = true,
        },
        new DepartmentEntity
        {
            RowKey = "Danos",
            Nombre = "Daños",
            Orden = 2,
            TieneSubmenu = true,
        },
        new DepartmentEntity
        {
            RowKey = "PazYSalvo",
            Nombre = "Paz y salvo",
            Orden = 3,
            TieneSubmenu = true,
        },
        new DepartmentEntity
        {
            RowKey = "OtrasConsultas",
            Nombre = "Otras consultas",
            Orden = 4,
            TieneSubmenu = true,
        },
        new DepartmentEntity
        {
            // Sin submenú ni asesora: este número solo recibe comprobantes de pago,
            // así que no se redirige por una "asesora" sino con un enlace directo
            // embebido en el propio mensaje de confirmación.
            RowKey = "ReportarPagos",
            Nombre = "Reportar pagos",
            Orden = 5,
            TieneSubmenu = false,
            MensajeDirecto = BuildReportarPagosMensaje(),
        },
    ];

    public static IReadOnlyList<DepartmentOptionEntity> Options { get; } =
    [
        Option("Facturacion", "PagoProveedores", "Pago de proveedores",
            "Hola, tengo una consulta sobre pago a proveedores.", 1),
        Option("Facturacion", "EstadoCuenta", "Estado de cuenta",
            "Hola, quisiera consultar mi estado de cuenta.", 2),

        Option("Danos", "InquietudesConvivencia", "Inquietudes de convivencia",
            "Hola, tengo una inquietud de convivencia que reportar.", 1),
        Option("Danos", "Mantenimientos", "Mantenimientos",
            "Hola, tengo una solicitud de mantenimiento.", 2),

        Option("PazYSalvo", "SolicitudPazYSalvo", "Solicitud de paz y salvo",
            "Hola, quisiera solicitar mi paz y salvo.", 1),
        Option("PazYSalvo", "Certificados", "Certificados",
            "Hola, necesito un certificado.", 2),

        Option("OtrasConsultas", "ConsultasGenerales", "Consultas generales",
            "Hola, tengo una consulta general.", 1),
        Option("OtrasConsultas", "EmergenciasFueraHorario", "Emergencias fuera del horario laboral",
            "Hola, tengo una emergencia fuera del horario laboral.", 2),
    ];

    private static DepartmentOptionEntity Option(
        string departmentId, string optionId, string etiqueta, string plantillaMensaje, int orden) => new()
    {
        PartitionKey = departmentId,
        RowKey = optionId,
        Etiqueta = etiqueta,
        NumeroAsesora = AsesorCristianNumero,
        PlantillaMensaje = plantillaMensaje,
        Orden = orden,
    };

    private static string BuildReportarPagosMensaje()
    {
        var mensajePrellenado = Uri.EscapeDataString("Hola, quiero reportar un pago.");
        return "Por favor envía el comprobante de tu pago directamente a este chat: " +
               $"https://wa.me/{AsesorCristianNumero}?text={mensajePrellenado}";
    }
}

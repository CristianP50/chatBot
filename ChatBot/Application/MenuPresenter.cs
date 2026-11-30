using ChatBot.Domain;

namespace ChatBot.Application;

/// <summary>
/// Respeta los límites reales de un Interactive List Message de WhatsApp: título de fila
/// ≤ 24 caracteres, descripción ≤ 72, botón ≤ 20, máximo 10 filas por mensaje (ver
/// CLAUDE.md). Dos de las ocho opciones del guion original ("Inquietudes de convivencia",
/// "Emergencias fuera del horario laboral") superan el límite de título: se truncan y el
/// texto completo se conserva en la descripción para no perder información.
/// </summary>
public class MenuPresenter : IMenuPresenter
{
    private const int RowTitleMaxLength = 24;
    private const int RowDescriptionMaxLength = 72;

    public InteractiveListMessage BuildMainMenu(IReadOnlyList<DepartmentEntity> departments)
    {
        var rows = departments.Select(d => BuildRow(d.RowKey, d.Nombre)).ToList();

        return new InteractiveListMessage(
            BodyText: "Hola 👋 Soy María, la asistente virtual de la administración. ¿En qué podemos ayudarte?",
            ButtonText: "Ver opciones",
            Sections: [new InteractiveListSection("Departamentos", rows)]);
    }

    public InteractiveListMessage BuildSubmenu(DepartmentEntity department, IReadOnlyList<DepartmentOptionEntity> options)
    {
        var rows = options.Select(o => BuildRow(o.RowKey, o.Etiqueta)).ToList();

        return new InteractiveListMessage(
            BodyText: $"*{department.Nombre}* — elige el motivo de tu solicitud:",
            ButtonText: "Seleccionar",
            Sections: [new InteractiveListSection(null, rows)]);
    }

    private static InteractiveListRow BuildRow(string id, string fullLabel)
    {
        if (fullLabel.Length <= RowTitleMaxLength)
        {
            return new InteractiveListRow(id, fullLabel);
        }

        var title = string.Concat(fullLabel.AsSpan(0, RowTitleMaxLength - 1), "…");
        var description = fullLabel.Length <= RowDescriptionMaxLength
            ? fullLabel
            : string.Concat(fullLabel.AsSpan(0, RowDescriptionMaxLength - 1), "…");

        return new InteractiveListRow(id, title, description);
    }
}

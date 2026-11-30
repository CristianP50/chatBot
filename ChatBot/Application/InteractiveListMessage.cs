namespace ChatBot.Application;

/// <summary>
/// Modelo de un mensaje de lista interactiva, agnóstico de la forma del payload de Meta.
/// Quien construye el menú (departamentos, submenús) no necesita conocer el formato de
/// Graph API; eso es responsabilidad exclusiva de la implementación de IWhatsAppSender.
/// </summary>
public record InteractiveListMessage(
    string BodyText,
    string ButtonText,
    IReadOnlyList<InteractiveListSection> Sections);

public record InteractiveListSection(
    string? Title,
    IReadOnlyList<InteractiveListRow> Rows);

public record InteractiveListRow(
    string Id,
    string Title,
    string? Description = null);

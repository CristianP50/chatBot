namespace ChatBot.Application;

/// <summary>
/// Modelo de un mensaje interactivo de botón CTA URL (ícono de enlace), agnóstico de la
/// forma del payload de Meta. Se usa para los enlaces wa.me de redirección a una asesora,
/// en vez de mandarlos como texto plano con la URL cruda.
/// </summary>
public record CtaUrlMessage(
    string BodyText,
    string DisplayText,
    string Url);

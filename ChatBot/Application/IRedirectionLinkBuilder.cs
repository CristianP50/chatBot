using ChatBot.Domain;

namespace ChatBot.Application;

/// <summary>
/// Construye el enlace público wa.me hacia la asesora responsable de una opción. El
/// copropietario debe pulsarlo y enviarlo él mismo: nunca se envía nada en su nombre.
/// </summary>
public interface IRedirectionLinkBuilder
{
    string Build(DepartmentOptionEntity option);
}

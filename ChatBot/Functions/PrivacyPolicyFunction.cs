using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace ChatBot.Functions;

/// <summary>
/// Página pública de política de privacidad del bot de WhatsApp, requerida por Meta para
/// publicar la App (pasar de modo "En desarrollo" a "Live"). No tiene relación con el
/// webhook ni con el orquestador: es contenido estático servido desde el mismo Function App
/// para no depender de hosting adicional.
/// </summary>
public class PrivacyPolicyFunction
{
    [Function("PrivacyPolicy")]
    public IActionResult Get(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "privacidad")] HttpRequest req)
    {
        return new ContentResult
        {
            Content = Html,
            ContentType = "text/html; charset=utf-8",
            StatusCode = (int)HttpStatusCode.OK,
        };
    }

    private const string Html = """
        <!doctype html>
        <html lang="es">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>Política de privacidad — Bot de WhatsApp</title>
        <style>
            body { font-family: -apple-system, Segoe UI, Arial, sans-serif; max-width: 720px; margin: 2rem auto; padding: 0 1rem; line-height: 1.6; color: #222; }
            h1 { font-size: 1.5rem; }
            h2 { font-size: 1.15rem; margin-top: 2rem; }
        </style>
        </head>
        <body>
        <h1>Política de privacidad del bot de WhatsApp</h1>
        <p>Última actualización: diciembre de 2026.</p>

        <h2>Responsable del tratamiento</h2>
        <p>
            Alba Lucía, en calidad de administradora de propiedad horizontal, es la responsable
            del tratamiento de los datos personales de los copropietarios que interactúan con
            este bot a través del número central de WhatsApp Business.
        </p>

        <h2>Qué datos se recogen</h2>
        <ul>
            <li>El número de WhatsApp (wa_id) y/o el identificador de usuario asignado por
                WhatsApp (user_id) de la persona que escribe al número central.</li>
            <li>El contenido de los mensajes enviados al bot mientras navega el menú de
                opciones (texto escrito o la opción seleccionada de una lista).</li>
        </ul>

        <h2>Para qué se usan</h2>
        <ul>
            <li>Identificar al copropietario dentro de la conversación y recordar en qué parte
                del menú se encuentra.</li>
            <li>Presentarle el menú de departamentos/opciones correspondiente.</li>
            <li>Redirigirlo, mediante un enlace de WhatsApp (wa.me), al asesor humano responsable
                del tipo de solicitud que eligió.</li>
        </ul>

        <h2>Conservación</h2>
        <p>
            Solo se conserva el estado mínimo necesario para la navegación del menú (en qué
            departamento/opción está el copropietario). El bot no construye un historial de
            conversación más allá de ese estado operativo.
        </p>

        <h2>Con quién se comparte</h2>
        <p>
            Los datos no se venden ni se comparten con terceros con fines comerciales. Se
            almacenan en Microsoft Azure (Azure Table Storage), usado únicamente como proveedor
            de infraestructura técnica.
        </p>

        <h2>Derechos del titular</h2>
        <p>
            De acuerdo con la Ley 1581 de 2012 (Colombia), puedes conocer, actualizar, rectificar
            o solicitar la supresión de tus datos personales, así como revocar la autorización
            otorgada para su tratamiento, escribiendo al siguiente correo de contacto.
        </p>

        <h2>Contacto</h2>
        <p>Correo para consultas de privacidad y datos personales: cristian.j96@hotmail.com</p>
        </body>
        </html>
        """;
}

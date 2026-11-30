namespace ChatBot.Application;

/// <summary>
/// Mensaje entrante ya normalizado desde el payload de Meta (Infrastructure/WhatsApp/Dtos/Inbound).
/// El orquestador decide qué hacer sin conocer la forma del webhook.
/// </summary>
/// <param name="UserId">user_id (BSUID) del remitente.</param>
/// <param name="PhoneNumber">wa_id si Meta lo envió; puramente informativo.</param>
/// <param name="Text">Texto libre, si el mensaje fue de tipo "text".</param>
/// <param name="SelectedOptionId">Id de la fila elegida, si el mensaje fue un list_reply.</param>
public record IncomingUserMessage(
    string UserId,
    string? PhoneNumber,
    string? Text,
    string? SelectedOptionId);

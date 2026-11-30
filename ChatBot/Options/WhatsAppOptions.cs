namespace ChatBot.Options;

/// <summary>
/// Configuración del número central de WhatsApp Cloud API. Se puebla desde Application
/// Settings (local.settings.json en desarrollo, Key Vault references en producción);
/// nunca se codifica ningún valor de esta clase en el código fuente.
/// </summary>
public class WhatsAppOptions
{
    public const string SectionName = "WhatsApp";

    public string AccessToken { get; set; } = string.Empty;
    public string PhoneNumberId { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = "v21.0";
    public string AppSecret { get; set; } = string.Empty;
    public string VerifyToken { get; set; } = string.Empty;
}

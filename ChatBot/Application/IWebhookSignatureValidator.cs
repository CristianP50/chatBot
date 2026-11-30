namespace ChatBot.Application;

/// <summary>
/// Valida que un POST al webhook realmente provenga de Meta, comparando
/// X-Hub-Signature-256 contra un HMAC-SHA256 del cuerpo crudo con el App Secret.
/// </summary>
public interface IWebhookSignatureValidator
{
    bool IsValid(ReadOnlySpan<byte> rawBody, string? signatureHeaderValue);
}

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ChatBot.Application;
using ChatBot.Options;
using Microsoft.Extensions.Options;

namespace ChatBot.Infrastructure.WhatsApp;

public class WebhookSignatureValidator : IWebhookSignatureValidator
{
    private const string SignaturePrefix = "sha256=";

    private readonly IOptionsMonitor<WhatsAppOptions> _options;

    public WebhookSignatureValidator(IOptionsMonitor<WhatsAppOptions> options)
    {
        _options = options;
    }

    public bool IsValid(ReadOnlySpan<byte> rawBody, string? signatureHeaderValue)
    {
        if (string.IsNullOrEmpty(signatureHeaderValue) ||
            !signatureHeaderValue.StartsWith(SignaturePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var appSecret = _options.CurrentValue.AppSecret;
        if (string.IsNullOrEmpty(appSecret))
        {
            return false;
        }

        var expectedHex = signatureHeaderValue[SignaturePrefix.Length..];
        if (!TryParseHex(expectedHex, out var expectedBytes))
        {
            return false;
        }

        var key = Encoding.UTF8.GetBytes(appSecret);
        var computedBytes = HMACSHA256.HashData(key, rawBody);

        return CryptographicOperations.FixedTimeEquals(computedBytes, expectedBytes);
    }

    private static bool TryParseHex(string hex, out byte[] bytes)
    {
        if (hex.Length % 2 != 0)
        {
            bytes = [];
            return false;
        }

        bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            if (!byte.TryParse(hex.AsSpan(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out bytes[i]))
            {
                return false;
            }
        }

        return true;
    }
}

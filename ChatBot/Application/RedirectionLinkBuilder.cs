using System.Text.RegularExpressions;
using ChatBot.Domain;

namespace ChatBot.Application;

/// <summary>
/// Número y texto salen siempre de DepartmentOptions (Table Storage), nunca de valores
/// fijos en código (regla del proyecto). El formato resultante coincide con el ejemplo
/// de Meta: espacios como %20, comas como %2C, etc. vía Uri.EscapeDataString.
/// </summary>
public partial class RedirectionLinkBuilder : IRedirectionLinkBuilder
{
    public string Build(DepartmentOptionEntity option)
    {
        var digitsOnly = NonDigits().Replace(option.NumeroAsesora, string.Empty);
        if (string.IsNullOrEmpty(digitsOnly))
        {
            throw new InvalidOperationException(
                $"La opción '{option.PartitionKey}/{option.RowKey}' no tiene un NumeroAsesora válido configurado.");
        }

        var encodedText = Uri.EscapeDataString(option.PlantillaMensaje ?? string.Empty);
        return $"https://wa.me/{digitsOnly}?text={encodedText}";
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}

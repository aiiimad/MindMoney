using System.Globalization;

namespace MindMoney.Application;

public static class InputParsing
{
    /// <summary>Accepts "1500", "1 500,50", "1500.50", "1.500,50" and similar inputs.</summary>
    public static bool TryAmount(string? text, out decimal amount, bool allowZero = false)
    {
        amount = 0;
        var cleaned = (text ?? string.Empty).Trim()
            .Replace("DH", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("\u00A0", string.Empty)
            .Replace("\u202F", string.Empty)
            .Replace(" ", string.Empty)
            .Replace("−", "-");

        if (cleaned.Length == 0)
        {
            return false;
        }

        var normalized = NormalizeSeparators(cleaned);

        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
        {
            return false;
        }

        return allowZero ? amount >= 0 : amount > 0;
    }

    /// <summary>Empty input is treated as zero; otherwise the normal amount rules apply.</summary>
    public static bool TryOptionalAmount(string? text, out decimal amount)
    {
        amount = 0;
        return string.IsNullOrWhiteSpace(text) || TryAmount(text, out amount, allowZero: true);
    }

    public static bool TryPercent(string? text, out decimal percent)
    {
        percent = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var cleaned = text.Trim().TrimEnd('%').Trim();
        if (!TryAmount(cleaned, out percent, allowZero: true))
        {
            return false;
        }

        return percent is >= 0 and <= 100;
    }

    public static bool TryDate(string? text, out DateOnly date)
    {        date = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var formats = new[] { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy" };

        if (DateTime.TryParseExact(text.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = DateOnly.FromDateTime(parsed);
            return true;
        }

        if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out parsed))
        {
            date = DateOnly.FromDateTime(parsed);
            return true;
        }

        return false;
    }

    private static string NormalizeSeparators(string input)
    {
        var lastComma = input.LastIndexOf(',');
        var lastDot = input.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            // Whichever separator comes last is the decimal one: 1.500,50 or 1,500.50.
            var decimalSeparator = lastComma > lastDot ? ',' : '.';
            var groupSeparator = decimalSeparator == ',' ? '.' : ',';
            var value = input.Replace(groupSeparator.ToString(), string.Empty, StringComparison.Ordinal);

            return decimalSeparator == ',' ? value.Replace(',', '.') : value;
        }

        if (lastComma >= 0)
        {
            var parts = input.Split(',');

            if (parts.Length == 2 && parts[1].Length is 1 or 2)
            {
                return input.Replace(',', '.');
            }

            if (parts.Length > 1 && parts.Skip(1).All(part => part.Length == 3))
            {
                return input.Replace(",", string.Empty, StringComparison.Ordinal);
            }

            return input.Replace(',', '.');
        }

        return input;
    }
}

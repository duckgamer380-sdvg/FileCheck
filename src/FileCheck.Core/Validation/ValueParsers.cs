using System.Globalization;

namespace FileCheck.Core.Validation;

/// <summary>Толерантный разбор дат и денежных сумм в форматах выгрузок.</summary>
public static class ValueParsers
{
    private static readonly string[] DateFormats =
    {
        "dd.MM.yyyy HH:mm:ss", "dd.MM.yyyy HH:mm", "dd.MM.yyyy",
        "d.M.yyyy H:mm:ss", "d.M.yyyy H:mm", "d.M.yyyy",
        "dd.MM.yyyyTHH:mm:ss", "dd.MM.yyyyTHH:mm",
        "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd",
        "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy",
        "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy HH:mm", "MM/dd/yyyy"
    };

    public static bool TryParseDate(string? text, out DateTime value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (DateTime.TryParseExact(trimmed, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value))
        {
            return true;
        }

        var ru = new CultureInfo("ru-RU");
        return DateTime.TryParse(trimmed, ru, DateTimeStyles.AllowWhiteSpaces, out value)
               || DateTime.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value);
    }

    public static bool TryParseMoney(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var s = text.Trim()
            .Replace('\u00A0', ' ')
            .Replace("\u2009", string.Empty)
            .Replace(" ", string.Empty)
            .Replace("₽", string.Empty)
            .Replace("руб.", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("руб", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("RUB", string.Empty, StringComparison.OrdinalIgnoreCase);

        if (s.Length == 0)
        {
            return false;
        }

        var lastComma = s.LastIndexOf(',');
        var lastDot = s.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            if (lastComma > lastDot)
            {
                s = s.Replace(".", string.Empty).Replace(',', '.');
            }
            else
            {
                s = s.Replace(",", string.Empty);
            }
        }
        else if (lastComma >= 0)
        {
            s = s.Count(c => c == ',') > 1
                ? s.Replace(",", string.Empty)
                : s.Replace(',', '.');
        }
        else if (lastDot >= 0 && s.Count(c => c == '.') > 1)
        {
            s = s.Replace(".", string.Empty);
        }

        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}

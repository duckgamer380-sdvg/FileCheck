using System.Text;

namespace FileCheck.Core.Validation;

/// <summary>
/// Определение кодировки текстового файла по BOM, иначе строгий UTF-8,
/// при ошибке — Windows-1251 (типично для выгрузок российских учётных систем).
/// </summary>
internal static class TextFileDecoder
{
    static TextFileDecoder()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>
    /// Декодирует байты файла. <c>IsWideUnicode</c> = true для UTF-16/UTF-32:
    /// для них нулевые байты — часть кодировки, а не признак двоичного файла.
    /// </summary>
    public static (string Text, string EncodingName, bool IsWideUnicode) Decode(byte[] bytes)
    {
        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return (new UTF32Encoding(false, false).GetString(bytes, 4, bytes.Length - 4), "UTF-32 LE", true);
        }

        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return (new UTF32Encoding(true, false).GetString(bytes, 4, bytes.Length - 4), "UTF-32 BE", true);
        }

        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return (new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3), "UTF-8 (BOM)", false);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 LE", true);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return (Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 BE", true);
        }

        try
        {
            var strictUtf8 = new UTF8Encoding(false, true);
            return (strictUtf8.GetString(bytes), "UTF-8", false);
        }
        catch (DecoderFallbackException)
        {
            return (Encoding.GetEncoding(1251).GetString(bytes), "Windows-1251", false);
        }
    }
}

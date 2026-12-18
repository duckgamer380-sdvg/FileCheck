using FileCheck.Core.Models;

namespace FileCheck.Core.Validation;

/// <summary>Определение формата файла по расширению, а для неизвестных расширений — по содержимому.</summary>
public static class FileFormatDetector
{
    public static FileFormat Detect(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Не задан путь к файлу.", nameof(path));
        }

        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension == ".xml")
        {
            return FileFormat.Xml;
        }

        if (extension is ".csv" or ".txt" or ".tsv")
        {
            return FileFormat.Csv;
        }

        var bytes = File.ReadAllBytes(path);
        if (bytes.Length == 0)
        {
            return FileFormat.Csv;
        }

        var (text, _, _) = TextFileDecoder.Decode(bytes);
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch) || ch == '\uFEFF')
            {
                continue;
            }

            return ch == '<' ? FileFormat.Xml : FileFormat.Csv;
        }

        return FileFormat.Csv;
    }
}

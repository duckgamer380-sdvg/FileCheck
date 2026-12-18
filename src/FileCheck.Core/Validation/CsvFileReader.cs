using System.Text;

namespace FileCheck.Core.Validation;

/// <summary>Строка CSV с номером физической строки, с которой она начинается.</summary>
internal sealed record CsvRawRow(int LineNumber, List<string> Values);

internal sealed class CsvParseResult
{
    public bool Success { get; init; } = true;

    public char Delimiter { get; init; } = ';';

    public List<CsvRawRow> Rows { get; init; } = new();

    public string? ErrorMessage { get; init; }

    public int ErrorLine { get; init; }
}

/// <summary>
/// Разбор CSV: автоопределение разделителя («;», табуляция, «,»), кавычки и удвоенные кавычки,
/// многострочные значения, пропуск пустых строк, учёт номеров физических строк.
/// </summary>
internal static class CsvFileReader
{
    public static CsvParseResult Parse(string text)
    {
        var delimiter = DetectDelimiter(text);
        var rows = new List<CsvRawRow>();
        var currentRow = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var line = 1;
        var rowStartLine = 1;
        var quoteStartLine = 1;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        field.Append("\r\n");
                        i++;
                    }
                    else
                    {
                        field.Append(c);
                    }

                    line++;
                }
                else
                {
                    field.Append(c);
                    if (c == '\n')
                    {
                        line++;
                    }
                }

                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
                quoteStartLine = line;
            }
            else if (c == delimiter)
            {
                currentRow.Add(field.ToString());
                field.Clear();
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                EndRow();
                line++;
                rowStartLine = line;
            }
            else
            {
                field.Append(c);
            }
        }

        if (inQuotes)
        {
            return new CsvParseResult
            {
                Success = false,
                Delimiter = delimiter,
                Rows = rows,
                ErrorLine = quoteStartLine,
                ErrorMessage = $"Некорректный CSV: не закрыта кавычка (строка {quoteStartLine})."
            };
        }

        EndRow();
        return new CsvParseResult { Success = true, Delimiter = delimiter, Rows = rows };

        void EndRow()
        {
            currentRow.Add(field.ToString());
            field.Clear();

            if (currentRow.Any(v => !string.IsNullOrWhiteSpace(v)))
            {
                rows.Add(new CsvRawRow(rowStartLine, new List<string>(currentRow)));
            }

            currentRow.Clear();
        }
    }

    private static char DetectDelimiter(string text)
    {
        var line = FirstNonEmptyLine(text);
        if (line.Length == 0)
        {
            return ';';
        }

        var semicolon = 0;
        var tab = 0;
        var comma = 0;
        var inQuotes = false;

        foreach (var c in line)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (inQuotes)
            {
                continue;
            }

            switch (c)
            {
                case ';':
                    semicolon++;
                    break;
                case '\t':
                    tab++;
                    break;
                case ',':
                    comma++;
                    break;
            }
        }

        if (semicolon >= tab && semicolon >= comma && semicolon > 0)
        {
            return ';';
        }

        if (tab >= semicolon && tab >= comma && tab > 0)
        {
            return '\t';
        }

        return comma > 0 ? ',' : ';';
    }

    private static string FirstNonEmptyLine(string text)
    {
        var start = 0;
        while (start < text.Length)
        {
            var end = start;
            while (end < text.Length && text[end] != '\r' && text[end] != '\n')
            {
                end++;
            }

            var line = text.Substring(start, end - start);
            if (!string.IsNullOrWhiteSpace(line))
            {
                return line;
            }

            start = end;
            while (start < text.Length && (text[start] == '\r' || text[start] == '\n'))
            {
                start++;
            }
        }

        return string.Empty;
    }
}

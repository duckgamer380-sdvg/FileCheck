using System.ComponentModel.DataAnnotations.Schema;

namespace FileCheck.Core.Models;

/// <summary>
/// Одно замечание проверки: ошибка или предупреждение.
/// Место определяется номером записи и/или строки файла.
/// </summary>
public class ValidationIssue
{
    public int Id { get; set; }

    /// <summary>Проверка, к которой относится замечание.</summary>
    public int RunId { get; set; }

    public ValidationRun? Run { get; set; }

    public IssueSeverity Severity { get; set; }

    public IssueScope Scope { get; set; }

    /// <summary>Машиночитаемый код замечания (например, FIELD_EMPTY, XML_MALFORMED).</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Номер записи (1 — первая запись данных).</summary>
    public int? RecordNumber { get; set; }

    /// <summary>Номер строки в файле (1 — первая строка файла).</summary>
    public int? LineNumber { get; set; }

    /// <summary>Название/имя поля, к которому относится замечание.</summary>
    public string? FieldName { get; set; }

    /// <summary>Значение поля (фрагмент), вызвавшее замечание.</summary>
    public string? Value { get; set; }

    /// <summary>Текст замечания.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Порядок вывода внутри проверки.</summary>
    public int SortOrder { get; set; }

    [NotMapped]
    public string SeverityText => DisplayText.Severity(Severity);

    [NotMapped]
    public string ScopeText => DisplayText.Scope(Scope);

    [NotMapped]
    public string FieldText => string.IsNullOrWhiteSpace(FieldName) ? "—" : FieldName;

    [NotMapped]
    public string ValueText => string.IsNullOrWhiteSpace(Value) ? "—" : Value;

    [NotMapped]
    public string LocationText
    {
        get
        {
            if (RecordNumber is int record && LineNumber is int line)
            {
                return $"запись {record}, строка {line}";
            }

            if (RecordNumber is int recordOnly)
            {
                return $"запись {recordOnly}";
            }

            if (LineNumber is int lineOnly)
            {
                return $"строка {lineOnly}";
            }

            return "файл целиком";
        }
    }
}

using FileCheck.Core.Models;

namespace FileCheck.Core.Validation;

/// <summary>
/// Накопитель замечаний проверки. Счётчики учитывают все замечания,
/// а в БД сохраняются первые <see cref="MaxStoredIssues"/> — защита от гигантских файлов.
/// </summary>
internal sealed class IssueCollector
{
    public const int MaxStoredIssues = 5000;

    private readonly List<ValidationIssue> _issues = new();
    private readonly List<string> _structureErrors = new();
    private bool _truncated;

    public int Errors { get; private set; }

    public int Warnings { get; private set; }

    public IReadOnlyList<ValidationIssue> Issues => _issues;

    public IReadOnlyList<string> StructureErrors => _structureErrors;

    public void Error(
        IssueScope scope,
        string code,
        string message,
        int? recordNumber = null,
        int? lineNumber = null,
        string? fieldName = null,
        string? value = null)
    {
        if (scope == IssueScope.Structure)
        {
            _structureErrors.Add(message);
        }

        Add(IssueSeverity.Error, scope, code, message, recordNumber, lineNumber, fieldName, value);
    }

    public void Warning(
        IssueScope scope,
        string code,
        string message,
        int? recordNumber = null,
        int? lineNumber = null,
        string? fieldName = null,
        string? value = null)
    {
        Add(IssueSeverity.Warning, scope, code, message, recordNumber, lineNumber, fieldName, value);
    }

    /// <summary>Добавляет итоговое предупреждение, если часть замечаний не поместилась в БД.</summary>
    public void AddTruncatedNotice()
    {
        if (!_truncated)
        {
            return;
        }

        Warnings++;
        if (_issues.Count < MaxStoredIssues)
        {
            _issues.Add(new ValidationIssue
            {
                Severity = IssueSeverity.Warning,
                Scope = IssueScope.Structure,
                Code = "ISSUES_TRUNCATED",
                Message = $"Показаны первые {MaxStoredIssues} замечаний; остальные не сохранены " +
                          "(итоговые счётчики учитывают все замечания).",
                SortOrder = _issues.Count + 1
            });
        }
    }

    private void Add(
        IssueSeverity severity,
        IssueScope scope,
        string code,
        string message,
        int? recordNumber,
        int? lineNumber,
        string? fieldName,
        string? value)
    {
        if (severity == IssueSeverity.Error)
        {
            Errors++;
        }
        else
        {
            Warnings++;
        }

        if (_issues.Count >= MaxStoredIssues)
        {
            _truncated = true;
            return;
        }

        _issues.Add(new ValidationIssue
        {
            Severity = severity,
            Scope = scope,
            Code = code,
            RecordNumber = recordNumber,
            LineNumber = lineNumber,
            FieldName = Truncate(fieldName, 200),
            Value = Truncate(value, 500),
            Message = Truncate(message, 2000) ?? string.Empty,
            SortOrder = _issues.Count + 1
        });
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (value is null)
        {
            return null;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}

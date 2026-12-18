using FileCheck.Core.Models;

namespace FileCheck.Core.Validation;

/// <summary>Итог проверки одного файла, выполненной через <see cref="ValidationService"/>.</summary>
public sealed class ValidationResult
{
    /// <summary>Проверка выполнена и её результат сохранён в БД.</summary>
    public bool Completed { get; init; }

    /// <summary>Идентификатор сохранённой проверки (0, если проверка не выполнена).</summary>
    public int RunId { get; init; }

    public string FileName { get; init; } = string.Empty;

    public string? FilePath { get; init; }

    public RunStatus Status { get; init; } = RunStatus.Failed;

    public int TotalRecords { get; init; }

    public int ValidRecords { get; init; }

    public int WarningRecords { get; init; }

    public int ErrorRecords { get; init; }

    public int ErrorsCount { get; init; }

    public int WarningsCount { get; init; }

    public string Message { get; init; } = string.Empty;

    public static ValidationResult Failed(string fileName, string message) => new()
    {
        Completed = false,
        FileName = fileName,
        Status = RunStatus.Failed,
        Message = message
    };
}

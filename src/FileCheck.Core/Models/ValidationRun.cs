using System.ComponentModel.DataAnnotations.Schema;

namespace FileCheck.Core.Models;

/// <summary>
/// Результат одной проверки файла: выбранный профиль, параметры файла,
/// счётчики записей, статус и найденные замечания.
/// Верхний уровень иерархии «проверка → замечание».
/// </summary>
public class ValidationRun
{
    public int Id { get; set; }

    /// <summary>Имя проверенного файла (без пути).</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Полный путь к файлу на момент проверки (может быть уже недоступен).</summary>
    public string? FilePath { get; set; }

    /// <summary>Формат файла: CSV или XML.</summary>
    public FileFormat Format { get; set; }

    /// <summary>Размер файла в байтах.</summary>
    public long FileSizeBytes { get; set; }

    /// <summary>SHA-256 содержимого файла.</summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>Дата и время проверки.</summary>
    public DateTime CheckedAt { get; set; }

    /// <summary>Профиль, по которому выполнялась проверка (может быть удалён позже).</summary>
    public int? ProfileId { get; set; }

    public ValidationProfile? Profile { get; set; }

    /// <summary>Имя профиля на момент проверки (сохраняется, даже если профиль удалён).</summary>
    public string ProfileName { get; set; } = string.Empty;

    /// <summary>Количество включённых правил в профиле на момент проверки.</summary>
    public int RuleCount { get; set; }

    /// <summary>Структура файла распознана (заголовок/XML и записи найдены).</summary>
    public bool StructureValid { get; set; } = true;

    /// <summary>Краткое описание структуры: кодировка, разделитель/корень, число записей.</summary>
    public string? StructureSummary { get; set; }

    /// <summary>Текст структурных ошибок (если структура нарушена).</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Всего записей (строк данных CSV / элементов записей XML).</summary>
    public int TotalRecords { get; set; }

    /// <summary>Записей без замечаний.</summary>
    public int ValidRecords { get; set; }

    /// <summary>Записей только с предупреждениями.</summary>
    public int WarningRecords { get; set; }

    /// <summary>Записей хотя бы с одной ошибкой.</summary>
    public int ErrorRecords { get; set; }

    /// <summary>Всего ошибок (структура + заголовок + записи).</summary>
    public int ErrorsCount { get; set; }

    /// <summary>Всего предупреждений.</summary>
    public int WarningsCount { get; set; }

    /// <summary>Итоговый статус проверки.</summary>
    public RunStatus Status { get; set; }

    /// <summary>Сохранённые замечания (до 5000 на проверку).</summary>
    public List<ValidationIssue> Issues { get; set; } = new();

    [NotMapped]
    public string FormatText => DisplayText.Format(Format);

    [NotMapped]
    public string StatusText => DisplayText.RunStatusText(Status);

    [NotMapped]
    public string CheckedAtText => CheckedAt.ToString("dd.MM.yyyy HH:mm", DisplayText.Culture);

    [NotMapped]
    public string SizeText => FileSizeBytes < 1024
        ? $"{FileSizeBytes} Б"
        : FileSizeBytes < 1024 * 1024
            ? $"{(FileSizeBytes / 1024.0).ToString("N1", DisplayText.Culture)} КБ"
            : $"{(FileSizeBytes / (1024.0 * 1024.0)).ToString("N1", DisplayText.Culture)} МБ";

    [NotMapped]
    public string ShortHash => FileHash.Length > 16 ? FileHash[..16] + "…" : FileHash;

    [NotMapped]
    public string StructureText => StructureValid ? "Корректна" : "Нарушена";

    [NotMapped]
    public string IssueCountsText => $"{ErrorsCount} / {WarningsCount}";

    [NotMapped]
    public string RecordsBreakdownText =>
        $"всего {TotalRecords} · без замечаний {ValidRecords} · с предупреждениями {WarningRecords} · с ошибками {ErrorRecords}";

    [NotMapped]
    public string IssuesLinkText => $"Показать замечания ({ErrorsCount + WarningsCount})";

    [NotMapped]
    public string FilePathText => string.IsNullOrWhiteSpace(FilePath) ? "—" : FilePath;

    [NotMapped]
    public bool HasIssues => ErrorsCount + WarningsCount > 0;

    [NotMapped]
    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);
}

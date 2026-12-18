using System.ComponentModel.DataAnnotations.Schema;

namespace FileCheck.Core.Models;

/// <summary>
/// Профиль проверки: набор правил для файлов одного формата (CSV или XML).
/// Встроенные профили создаются при инициализации БД и защищены от изменения;
/// для собственных наборов полей создаётся копия профиля.
/// </summary>
public class ValidationProfile
{
    public const string DefaultXmlRecordElements =
        "Receipt, Чек, Document, Документ, Check, FiscalDocument, ФискальныйДокумент";

    public int Id { get; set; }

    /// <summary>Уникальное имя профиля.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Формат файлов, для которых предназначен профиль.</summary>
    public FileFormat Format { get; set; }

    /// <summary>
    /// Для XML — имена элементов записей через запятую (без учёта регистра).
    /// Для CSV не используется.
    /// </summary>
    public string? RecordElements { get; set; }

    /// <summary>Описание профиля.</summary>
    public string? Description { get; set; }

    /// <summary>Профиль поставляется вместе с компонентом (защищён от изменения и удаления).</summary>
    public bool IsBuiltIn { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>Правила проверки профиля.</summary>
    public List<ValidationRule> Rules { get; set; } = new();

    [NotMapped]
    public string FormatText => DisplayText.Format(Format);

    [NotMapped]
    public string BuiltInText => IsBuiltIn ? "встроенный" : "пользовательский";

    [NotMapped]
    public string RulesSummary =>
        $"правил: {Rules.Count} · обязательных: {Rules.Count(r => r.IsRequired && r.IsEnabled)} · включённых: {Rules.Count(r => r.IsEnabled)}";

    [NotMapped]
    public string DescriptionText => string.IsNullOrWhiteSpace(Description) ? "Описание не задано." : Description;

    [NotMapped]
    public string RecordElementsText => string.IsNullOrWhiteSpace(RecordElements)
        ? DefaultXmlRecordElements
        : RecordElements;

    [NotMapped]
    public string Header => $"{Name} · {FormatText}";

    [NotMapped]
    public bool IsEditable => !IsBuiltIn;
}

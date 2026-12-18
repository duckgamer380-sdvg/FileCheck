using System.ComponentModel.DataAnnotations.Schema;

namespace FileCheck.Core.Models;

/// <summary>
/// Правило проверки одного поля в файле. Поле ищется по основному имени
/// <see cref="FieldName"/> и синонимам <see cref="Aliases"/> (через «;»).
/// Для CSV имя сравнивается с заголовком колонки, для XML — с локальным именем
/// элемента/атрибута либо с путём вида <c>Requisites.Total</c> или <c>@Fd</c>.
/// </summary>
public class ValidationRule
{
    public int Id { get; set; }

    /// <summary>Профиль проверки, которому принадлежит правило.</summary>
    public int ProfileId { get; set; }

    public ValidationProfile? Profile { get; set; }

    /// <summary>Основное имя поля в файле (или путь для XML).</summary>
    public string FieldName { get; set; } = string.Empty;

    /// <summary>Понятное человеку название поля (выводится в замечаниях).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Дополнительные имена/синонимы поля через «;».</summary>
    public string? Aliases { get; set; }

    /// <summary>Ожидаемый тип значения.</summary>
    public FieldDataType DataType { get; set; } = FieldDataType.String;

    /// <summary>Поле обязательно к заполнению.</summary>
    public bool IsRequired { get; set; }

    /// <summary>Правило включено в проверку.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Минимальная длина значения (в символах).</summary>
    public int? MinLength { get; set; }

    /// <summary>Максимальная длина значения (в символах).</summary>
    public int? MaxLength { get; set; }

    /// <summary>Регулярное выражение для значения (необязательно).</summary>
    public string? Pattern { get; set; }

    /// <summary>Минимальное числовое значение (для Integer/Decimal).</summary>
    public decimal? MinValue { get; set; }

    /// <summary>Максимальное числовое значение (для Integer/Decimal).</summary>
    public decimal? MaxValue { get; set; }

    /// <summary>Порядок вывода правила.</summary>
    public int SortOrder { get; set; }

    /// <summary>Произвольный комментарий к правилу.</summary>
    public string? Comment { get; set; }

    [NotMapped]
    public string FieldLabel => string.IsNullOrWhiteSpace(Title) ? FieldName : Title;

    [NotMapped]
    public string DataTypeText => DisplayText.DataType(DataType);

    [NotMapped]
    public string AliasesText => string.IsNullOrWhiteSpace(Aliases) ? "—" : Aliases;

    [NotMapped]
    public string ConstraintsText
    {
        get
        {
            var parts = new List<string>
            {
                IsRequired ? "обязательное" : "необязательное",
                DataTypeText
            };

            var length = LengthRangeText();
            if (length.Length > 0)
            {
                parts.Add(length);
            }

            var range = ValueRangeText();
            if (range.Length > 0)
            {
                parts.Add(range);
            }

            if (!string.IsNullOrWhiteSpace(Pattern))
            {
                parts.Add("шаблон: " + Pattern);
            }

            if (!IsEnabled)
            {
                parts.Insert(0, "выключено");
            }

            return string.Join(" · ", parts);
        }
    }

    /// <summary>Копия правила для редактирования в диалоге или дублирования профиля.</summary>
    public ValidationRule Clone()
    {
        return new ValidationRule
        {
            Id = Id,
            ProfileId = ProfileId,
            FieldName = FieldName,
            Title = Title,
            Aliases = Aliases,
            DataType = DataType,
            IsRequired = IsRequired,
            IsEnabled = IsEnabled,
            MinLength = MinLength,
            MaxLength = MaxLength,
            Pattern = Pattern,
            MinValue = MinValue,
            MaxValue = MaxValue,
            SortOrder = SortOrder,
            Comment = Comment
        };
    }

    private string LengthRangeText()
    {
        if (MinLength is int min && MaxLength is int max)
        {
            return $"длина {min}–{max}";
        }

        if (MinLength is int minOnly)
        {
            return $"длина от {minOnly}";
        }

        if (MaxLength is int maxOnly)
        {
            return $"длина до {maxOnly}";
        }

        return string.Empty;
    }

    private string ValueRangeText()
    {
        if (DataType is not (FieldDataType.Integer or FieldDataType.Decimal))
        {
            return string.Empty;
        }

        static string Number(decimal value) => value.ToString("0.####", DisplayText.Culture);

        if (MinValue is decimal min && MaxValue is decimal max)
        {
            return $"значение от {Number(min)} до {Number(max)}";
        }

        if (MinValue is decimal minOnly)
        {
            return $"значение не меньше {Number(minOnly)}";
        }

        if (MaxValue is decimal maxOnly)
        {
            return $"значение не больше {Number(maxOnly)}";
        }

        return string.Empty;
    }
}

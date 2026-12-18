using System.Text.RegularExpressions;
using FileCheck.Core.Data;
using FileCheck.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.Core.Profiles;

/// <summary>
/// Управление профилями проверки и их правилами. Встроенные профили защищены от изменения:
/// для собственных наборов полей создаётся копия профиля (<see cref="DuplicateProfile"/>).
/// </summary>
public sealed class ProfileService
{
    private const string BuiltInEditError =
        "Встроенный профиль защищён от изменений. Создайте его копию и редактируйте копию.";

    private readonly IDbContextFactory<FileCheckDbContext> _factory;

    public ProfileService(IDbContextFactory<FileCheckDbContext> factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    /// <summary>Все профили с правилами (встроенные — первыми, затем пользовательские).</summary>
    public List<ValidationProfile> GetProfiles()
    {
        using var db = _factory.CreateDbContext();
        var profiles = db.Profiles.AsNoTracking().Include(p => p.Rules).ToList();

        foreach (var profile in profiles)
        {
            profile.Rules = profile.Rules
                .OrderBy(r => r.SortOrder)
                .ThenBy(r => r.Id)
                .ToList();
        }

        return profiles
            .OrderBy(p => p.Format)
            .ThenByDescending(p => p.IsBuiltIn)
            .ThenBy(p => p.Id)
            .ToList();
    }

    /// <summary>Создаёт копию профиля с правилами. Копия доступна для редактирования и удаления.</summary>
    public ValidationProfile? DuplicateProfile(int profileId)
    {
        using var db = _factory.CreateDbContext();
        var source = db.Profiles
            .AsNoTracking()
            .Include(p => p.Rules)
            .FirstOrDefault(p => p.Id == profileId);

        if (source is null)
        {
            return null;
        }

        var existingNames = db.Profiles.Select(p => p.Name).ToList();
        var now = DateTime.Now;
        var copy = new ValidationProfile
        {
            Name = BuildCopyName(source.Name, existingNames),
            Format = source.Format,
            RecordElements = source.RecordElements,
            Description = source.Description,
            IsBuiltIn = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        var order = 1;
        foreach (var sourceRule in source.Rules.OrderBy(r => r.SortOrder).ThenBy(r => r.Id))
        {
            copy.Rules.Add(new ValidationRule
            {
                FieldName = sourceRule.FieldName,
                Title = sourceRule.Title,
                Aliases = sourceRule.Aliases,
                DataType = sourceRule.DataType,
                IsRequired = sourceRule.IsRequired,
                IsEnabled = sourceRule.IsEnabled,
                MinLength = sourceRule.MinLength,
                MaxLength = sourceRule.MaxLength,
                Pattern = sourceRule.Pattern,
                MinValue = sourceRule.MinValue,
                MaxValue = sourceRule.MaxValue,
                SortOrder = order++,
                Comment = sourceRule.Comment
            });
        }

        db.Profiles.Add(copy);
        db.SaveChanges();
        return copy;
    }

    /// <summary>Добавляет правило в пользовательский профиль.</summary>
    public ValidationRule AddRule(int profileId, ValidationRule draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var normalized = NormalizeDraft(draft);

        using var db = _factory.CreateDbContext();
        var profile = db.Profiles.FirstOrDefault(p => p.Id == profileId)
                      ?? throw new InvalidOperationException("Профиль проверки не найден.");
        EnsureEditable(profile);

        var maxOrder = db.Rules
            .Where(r => r.ProfileId == profileId)
            .Select(r => (int?)r.SortOrder)
            .Max() ?? 0;

        var rule = new ValidationRule
        {
            ProfileId = profileId,
            FieldName = normalized.FieldName,
            Title = normalized.Title,
            Aliases = normalized.Aliases,
            DataType = normalized.DataType,
            IsRequired = normalized.IsRequired,
            IsEnabled = normalized.IsEnabled,
            MinLength = normalized.MinLength,
            MaxLength = normalized.MaxLength,
            Pattern = normalized.Pattern,
            MinValue = normalized.MinValue,
            MaxValue = normalized.MaxValue,
            SortOrder = maxOrder + 1,
            Comment = normalized.Comment
        };

        db.Rules.Add(rule);
        profile.UpdatedAt = DateTime.Now;
        db.SaveChanges();
        return rule;
    }

    /// <summary>Обновляет правило пользовательского профиля.</summary>
    public ValidationRule UpdateRule(ValidationRule draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (draft.Id <= 0)
        {
            throw new ArgumentException("Не задан идентификатор правила.", nameof(draft));
        }

        var normalized = NormalizeDraft(draft);

        using var db = _factory.CreateDbContext();
        var rule = db.Rules.FirstOrDefault(r => r.Id == draft.Id)
                   ?? throw new InvalidOperationException("Правило не найдено.");
        var profile = db.Profiles.FirstOrDefault(p => p.Id == rule.ProfileId)
                      ?? throw new InvalidOperationException("Профиль проверки не найден.");
        EnsureEditable(profile);

        rule.FieldName = normalized.FieldName;
        rule.Title = normalized.Title;
        rule.Aliases = normalized.Aliases;
        rule.DataType = normalized.DataType;
        rule.IsRequired = normalized.IsRequired;
        rule.IsEnabled = normalized.IsEnabled;
        rule.MinLength = normalized.MinLength;
        rule.MaxLength = normalized.MaxLength;
        rule.Pattern = normalized.Pattern;
        rule.MinValue = normalized.MinValue;
        rule.MaxValue = normalized.MaxValue;
        rule.Comment = normalized.Comment;

        profile.UpdatedAt = DateTime.Now;
        db.SaveChanges();
        return rule;
    }

    /// <summary>Быстрое включение/выключение правила и признака обязательности (чекбоксы в таблице).</summary>
    public void SetRuleFlags(int ruleId, bool isRequired, bool isEnabled)
    {
        using var db = _factory.CreateDbContext();
        var rule = db.Rules.FirstOrDefault(r => r.Id == ruleId)
                   ?? throw new InvalidOperationException("Правило не найдено.");
        var profile = db.Profiles.FirstOrDefault(p => p.Id == rule.ProfileId)
                      ?? throw new InvalidOperationException("Профиль проверки не найден.");
        EnsureEditable(profile);

        rule.IsRequired = isRequired;
        rule.IsEnabled = isEnabled;
        profile.UpdatedAt = DateTime.Now;
        db.SaveChanges();
    }

    public bool DeleteRule(int ruleId)
    {
        using var db = _factory.CreateDbContext();
        var rule = db.Rules.FirstOrDefault(r => r.Id == ruleId);
        if (rule is null)
        {
            return false;
        }

        var profile = db.Profiles.FirstOrDefault(p => p.Id == rule.ProfileId)
                      ?? throw new InvalidOperationException("Профиль проверки не найден.");
        EnsureEditable(profile);

        db.Rules.Remove(rule);
        profile.UpdatedAt = DateTime.Now;
        db.SaveChanges();
        return true;
    }

    /// <summary>Удаляет пользовательский профиль. История проверок сохраняется (ProfileName, ProfileId = null).</summary>
    public bool DeleteProfile(int profileId)
    {
        using var db = _factory.CreateDbContext();
        var profile = db.Profiles.FirstOrDefault(p => p.Id == profileId);
        if (profile is null)
        {
            return false;
        }

        EnsureEditable(profile);
        db.Profiles.Remove(profile);
        db.SaveChanges();
        return true;
    }

    /// <summary>Проверяет и нормализует правило перед сохранением; бросает ArgumentException с понятным текстом.</summary>
    public static ValidationRule NormalizeDraft(ValidationRule draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var copy = draft.Clone();

        if (!Enum.IsDefined(copy.DataType))
        {
            throw new ArgumentException("Выберите тип данных поля.");
        }

        copy.FieldName = (copy.FieldName ?? string.Empty).Trim();
        copy.Title = (copy.Title ?? string.Empty).Trim();
        copy.Aliases = NormalizeAliases(copy.Aliases);
        copy.Pattern = string.IsNullOrWhiteSpace(copy.Pattern) ? null : copy.Pattern.Trim();
        copy.Comment = string.IsNullOrWhiteSpace(copy.Comment) ? null : copy.Comment.Trim();

        if (copy.FieldName.Length == 0)
        {
            throw new ArgumentException("Укажите имя поля в файле (для XML допускается путь или @атрибут).");
        }

        if (copy.FieldName.Length > 200)
        {
            throw new ArgumentException("Имя поля не должно превышать 200 символов.");
        }

        if (copy.Title.Length == 0)
        {
            copy.Title = copy.FieldName;
        }

        if (copy.Title.Length > 200)
        {
            throw new ArgumentException("Название поля не должно превышать 200 символов.");
        }

        if (copy.Aliases is { Length: > 1000 })
        {
            throw new ArgumentException("Список синонимов не должен превышать 1000 символов.");
        }

        if (copy.Comment is { Length: > 500 })
        {
            throw new ArgumentException("Комментарий не должен превышать 500 символов.");
        }

        if (copy.MinLength is < 0)
        {
            throw new ArgumentException("Минимальная длина не может быть отрицательной.");
        }

        if (copy.MaxLength is < 0)
        {
            throw new ArgumentException("Максимальная длина не может быть отрицательной.");
        }

        if (copy.MinLength is int minLength && copy.MaxLength is int maxLength && minLength > maxLength)
        {
            throw new ArgumentException("Минимальная длина больше максимальной.");
        }

        if (copy.MinValue is decimal minValue && copy.MaxValue is decimal maxValue && minValue > maxValue)
        {
            throw new ArgumentException("Минимальное значение больше максимального.");
        }

        if (copy.Pattern is not null)
        {
            if (copy.Pattern.Length > 500)
            {
                throw new ArgumentException("Шаблон не должен превышать 500 символов.");
            }

            try
            {
                _ = new Regex(copy.Pattern, RegexOptions.CultureInvariant);
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException("Некорректный шаблон регулярного выражения: " + ex.Message);
            }
        }

        return copy;
    }

    private static void EnsureEditable(ValidationProfile profile)
    {
        if (profile.IsBuiltIn)
        {
            throw new InvalidOperationException(BuiltInEditError);
        }
    }

    private static string? NormalizeAliases(string? aliases)
    {
        if (string.IsNullOrWhiteSpace(aliases))
        {
            return null;
        }

        var items = aliases
            .Split(new[] { ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (items.Count == 0)
        {
            return null;
        }

        var result = string.Join("; ", items);
        return result.Length > 1000 ? result[..1000] : result;
    }

    private static string BuildCopyName(string sourceName, IEnumerable<string> existingNames)
    {
        var existing = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var counter = 1; ; counter++)
        {
            var suffix = counter == 1 ? " (копия)" : $" (копия {counter})";
            var maxBaseLength = Math.Max(1, 200 - suffix.Length);
            var baseName = sourceName.Length > maxBaseLength ? sourceName[..maxBaseLength] : sourceName;
            var candidate = baseName + suffix;
            if (!existing.Contains(candidate))
            {
                return candidate;
            }
        }
    }
}

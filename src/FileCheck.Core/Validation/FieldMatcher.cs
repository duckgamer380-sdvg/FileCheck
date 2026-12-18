using System.Text;
using FileCheck.Core.Models;

namespace FileCheck.Core.Validation;

/// <summary>Поле, извлечённое из записи файла (колонка CSV или элемент/атрибут XML).</summary>
public sealed record FileField(string Path, string LocalName, string Value, int LineNumber);

/// <summary>Нормализация имён полей и сопоставление правила с полями файла.</summary>
public static class NameNormalizer
{
    /// <summary>Имя без регистра, пробелов и знаков препинания; «ё» → «е».</summary>
    public static string NormalizeName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var raw in value.Trim().ToLowerInvariant())
        {
            var ch = raw == 'ё' ? 'е' : raw;
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    /// <summary>Путь XML: сохраняются точки и «@» (атрибуты), остальные знаки отбрасываются.</summary>
    public static string NormalizePath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var raw in value.Trim().ToLowerInvariant())
        {
            var ch = raw == 'ё' ? 'е' : raw;
            if (char.IsLetterOrDigit(ch) || ch is '.' or '@')
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}

/// <summary>
/// Сопоставляет правило с полем файла по основному имени и синонимам.
/// Простые имена сравниваются с локальным именем (для CSV — с заголовком колонки),
/// имена с точкой или «@» — с полным путём XML (Requisites.Total, @Fd).
/// </summary>
public sealed class FieldMatcher
{
    private readonly HashSet<string> _nameKeys = new(StringComparer.Ordinal);
    private readonly HashSet<string> _pathKeys = new(StringComparer.Ordinal);

    public FieldMatcher(ValidationRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Rule = rule;

        AddAlias(rule.FieldName);
        if (!string.IsNullOrWhiteSpace(rule.Aliases))
        {
            foreach (var alias in rule.Aliases.Split(
                         new[] { ';', '\r', '\n' },
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                AddAlias(alias);
            }
        }

        if (_nameKeys.Count == 0 && _pathKeys.Count == 0)
        {
            var fallback = NameNormalizer.NormalizeName(rule.FieldName);
            if (fallback.Length > 0)
            {
                _nameKeys.Add(fallback);
            }
        }
    }

    public ValidationRule Rule { get; }

    /// <summary>Правило подходит к полю записи XML.</summary>
    public bool Matches(FileField field)
    {
        if (_nameKeys.Count > 0 && _nameKeys.Contains(NameNormalizer.NormalizeName(field.LocalName)))
        {
            return true;
        }

        return _pathKeys.Count > 0 && _pathKeys.Contains(NameNormalizer.NormalizePath(field.Path));
    }

    /// <summary>Правило подходит к колонке заголовка CSV.</summary>
    public bool MatchesHeader(string? headerName)
    {
        var key = NameNormalizer.NormalizeName(headerName);
        if (key.Length == 0)
        {
            return false;
        }

        if (_nameKeys.Contains(key))
        {
            return true;
        }

        return _pathKeys.Count > 0 && _pathKeys.Contains(NameNormalizer.NormalizePath(headerName));
    }

    private void AddAlias(string? alias)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            return;
        }

        var trimmed = alias.Trim();
        if (trimmed.Contains('.') || trimmed.Contains('@'))
        {
            var pathKey = NameNormalizer.NormalizePath(trimmed);
            if (pathKey.Length > 0)
            {
                _pathKeys.Add(pathKey);
            }
        }
        else
        {
            var nameKey = NameNormalizer.NormalizeName(trimmed);
            if (nameKey.Length > 0)
            {
                _nameKeys.Add(nameKey);
            }
        }
    }
}

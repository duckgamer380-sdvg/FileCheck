using System.Xml;
using System.Xml.Linq;
using FileCheck.Core.Models;

namespace FileCheck.Core.Validation;

/// <summary>Запись XML: поля (элементы и атрибуты) и номер строки элемента записи.</summary>
internal sealed class XmlRecord
{
    public int LineNumber { get; init; }

    public List<FileField> Fields { get; init; } = new();
}

internal sealed class XmlParseResult
{
    public bool Parsed { get; init; }

    public string? ErrorCode { get; init; }

    public string? ErrorMessage { get; init; }

    public string RootName { get; init; } = string.Empty;

    public List<XmlRecord> Records { get; init; } = new();
}

/// <summary>
/// Разбор XML: защита от DTD/XXE, поиск элементов записей по именам из профиля,
/// «плоское» представление полей записи (путь элемента, атрибуты) с номерами строк.
/// </summary>
internal static class XmlFileReader
{
    public static IReadOnlyList<string> ResolveRecordElementNames(string? configured)
    {
        var raw = string.IsNullOrWhiteSpace(configured)
            ? ValidationProfile.DefaultXmlRecordElements
            : configured;

        var names = raw
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return names.Count > 0
            ? names
            : ValidationProfile.DefaultXmlRecordElements
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
    }

    public static XmlParseResult Parse(string text, IReadOnlyCollection<string> recordElementNames)
    {
        XDocument document;
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                CheckCharacters = true
            };

            using var stringReader = new StringReader(text);
            using var reader = XmlReader.Create(stringReader, settings);
            document = XDocument.Load(reader, LoadOptions.SetLineInfo);
        }
        catch (XmlException ex)
        {
            var location = ex.LineNumber > 0
                ? $" (строка {ex.LineNumber}, позиция {ex.LinePosition})"
                : string.Empty;
            return new XmlParseResult
            {
                Parsed = false,
                ErrorCode = "XML_MALFORMED",
                ErrorMessage = $"XML не корректен{location}: {ex.Message}"
            };
        }

        var root = document.Root;
        if (root is null)
        {
            return new XmlParseResult
            {
                Parsed = false,
                ErrorCode = "XML_ROOT_MISSING",
                ErrorMessage = "XML-документ пуст."
            };
        }

        var names = new HashSet<string>(recordElementNames, StringComparer.OrdinalIgnoreCase);
        bool IsRecordElement(XElement element) => names.Contains(element.Name.LocalName);

        var candidates = root.DescendantsAndSelf()
            .Where(IsRecordElement)
            .Where(e => !e.Ancestors().Any(IsRecordElement))
            .ToList();

        if (candidates.Count == 0)
        {
            if (!root.HasElements)
            {
                return new XmlParseResult
                {
                    Parsed = false,
                    ErrorCode = "XML_RECORDS_NOT_FOUND",
                    RootName = root.Name.LocalName,
                    ErrorMessage = $"В XML не найдены элементы записей (ожидались: {string.Join(", ", names)})."
                };
            }

            // Допускаем одну запись без обёртки или контейнер с дочерними элементами-записями.
            var childContainers = root.Elements().Where(e => e.HasElements).ToList();
            if (childContainers.Count > 0)
            {
                candidates.AddRange(childContainers);
            }
            else
            {
                candidates.Add(root);
            }
        }

        var records = new List<XmlRecord>(candidates.Count);
        foreach (var element in candidates)
        {
            var recordLine = LineOf(element, 0);
            var fields = new List<FileField>();

            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration)
                {
                    continue;
                }

                fields.Add(new FileField(
                    "@" + attribute.Name.LocalName,
                    attribute.Name.LocalName,
                    attribute.Value.Trim(),
                    LineOf(attribute, recordLine)));
            }

            foreach (var child in element.Elements())
            {
                Flatten(child, string.Empty, fields);
            }

            records.Add(new XmlRecord { LineNumber = recordLine, Fields = fields });
        }

        return new XmlParseResult
        {
            Parsed = true,
            RootName = root.Name.LocalName,
            Records = records
        };
    }

    private static void Flatten(XElement element, string prefix, List<FileField> fields)
    {
        var localName = element.Name.LocalName;
        var path = string.IsNullOrEmpty(prefix) ? localName : prefix + "." + localName;
        var elementLine = LineOf(element, 0);

        if (element.HasElements)
        {
            foreach (var child in element.Elements())
            {
                Flatten(child, path, fields);
            }
        }
        else
        {
            fields.Add(new FileField(path, localName, element.Value.Trim(), elementLine));
        }

        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
            {
                continue;
            }

            fields.Add(new FileField(
                path + "@" + attribute.Name.LocalName,
                attribute.Name.LocalName,
                attribute.Value.Trim(),
                LineOf(attribute, elementLine)));
        }
    }

    private static int LineOf(XObject? obj, int fallback)
    {
        return obj is IXmlLineInfo info && info.HasLineInfo() && info.LineNumber > 0
            ? info.LineNumber
            : fallback;
    }
}

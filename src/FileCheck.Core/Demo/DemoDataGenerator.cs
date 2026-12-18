using System.Globalization;
using System.Text;
using FileCheck.Core.Data;
using FileCheck.Core.Models;
using FileCheck.Core.Validation;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.Core.Demo;

/// <summary>
/// Генерация демонстрационных файлов (CSV и XML) и их проверка штатным
/// <see cref="ValidationService"/>. Используется для первичного наполнения демо-БД
/// и кнопки «Демо-данные» в демонстрационном хосте.
/// </summary>
public sealed class DemoDataGenerator
{
    private const string CsvHeader =
        "НомерФД;ФискальныйПризнак;НомерФН;РегНомерККТ;ИНН;Наименование;ДатаРасчета;ТипОперации;" +
        "Сумма;Наличными;Безналичными;НДС;СНО;Комментарий";

    private const string Fn = "7380440500223344";
    private const string Kkt = "0001234567890123";
    private const string Buyer = "ООО «Ромашка»";

    private readonly IDbContextFactory<FileCheckDbContext> _factory;
    private readonly string _demoDirectory;

    public DemoDataGenerator(IDbContextFactory<FileCheckDbContext> factory, string demoDirectory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _demoDirectory = string.IsNullOrWhiteSpace(demoDirectory)
            ? Path.Combine(Path.GetTempPath(), "FileCheck", "demo")
            : demoDirectory;
    }

    /// <summary>Каталог, в который записываются демонстрационные файлы.</summary>
    public string DemoDirectory => _demoDirectory;

    /// <summary>
    /// Первичный набор из 7 проверок: успешные CSV/XML, CSV с предупреждениями,
    /// CSV/XML с ошибками в записях и файлы с нарушенной структурой.
    /// </summary>
    public List<ValidationResult> GenerateInitial()
    {
        var (csvProfileId, xmlProfileId) = ResolveProfileIds();
        var service = new ValidationService(_factory);
        var results = new List<ValidationResult>();

        results.Add(Check(service, csvProfileId, "receipts_2026_12_ok.csv", BuildCsvOk(seed: 42)));
        results.Add(Check(service, csvProfileId, "receipts_2026_12_warnings.csv", BuildCsvWarnings()));
        results.Add(Check(service, csvProfileId, "receipts_2026_12_errors.csv", BuildCsvErrors()));
        results.Add(Check(service, csvProfileId, "receipts_structure_broken.csv", BuildCsvBrokenStructure()));
        results.Add(Check(service, xmlProfileId, "ofd_export_2026_12_ok.xml", BuildXmlOk(seed: 42)));
        results.Add(Check(service, xmlProfileId, "ofd_export_2026_12_errors.xml", BuildXmlErrors()));
        results.Add(Check(service, xmlProfileId, "ofd_export_malformed.xml", BuildXmlMalformed()));

        return results;
    }

    /// <summary>
    /// Дополнительная пара проверок: CSV со случайными данными и ошибками в записях
    /// и корректный XML. Имена файлов уникальны для каждого запуска.
    /// </summary>
    public List<ValidationResult> GenerateRandom(int? seed = null)
    {
        var random = new Random(seed ?? Environment.TickCount);
        var (csvProfileId, xmlProfileId) = ResolveProfileIds();
        var service = new ValidationService(_factory);
        var results = new List<ValidationResult>();
        var stamp = $"{DateTime.Now:yyyyMMdd_HHmmss}_{random.Next(100, 1000)}";

        var csvSeed = random.Next();
        results.Add(Check(service, csvProfileId, $"receipts_demo_{stamp}.csv", BuildRandomCsvWithErrors(csvSeed)));
        results.Add(Check(service, xmlProfileId, $"ofd_export_demo_{stamp}.xml", BuildXmlOk(random.Next(1, 10000), minRecords: 2, maxRecords: 4)));

        return results;
    }

    private ValidationResult Check(ValidationService service, int profileId, string fileName, string content)
    {
        Directory.CreateDirectory(_demoDirectory);
        var path = Path.Combine(_demoDirectory, fileName);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return service.CheckFile(path, profileId);
    }

    private (int CsvProfileId, int XmlProfileId) ResolveProfileIds()
    {
        using var db = _factory.CreateDbContext();
        BuiltInProfiles.EnsureSeeded(db);

        var profiles = db.Profiles.AsNoTracking()
            .Select(p => new { p.Id, p.Name, p.Format, p.IsBuiltIn })
            .ToList();

        var csv = profiles.FirstOrDefault(p => p.Name == BuiltInProfiles.CsvProfileName && p.IsBuiltIn)
                  ?? profiles.FirstOrDefault(p => p.Format == FileFormat.Csv)
                  ?? throw new InvalidOperationException("Не найден профиль проверки CSV.");
        var xml = profiles.FirstOrDefault(p => p.Name == BuiltInProfiles.XmlProfileName && p.IsBuiltIn)
                  ?? profiles.FirstOrDefault(p => p.Format == FileFormat.Xml)
                  ?? throw new InvalidOperationException("Не найден профиль проверки XML.");

        return (csv.Id, xml.Id);
    }

    // ---------- CSV ----------

    private static string BuildCsvOk(int seed)
    {
        var random = new Random(seed);
        var builder = new StringBuilder();
        builder.AppendLine(CsvHeader);

        var baseFd = 51000 + random.Next(1, 400);
        for (var i = 0; i < 5; i++)
        {
            var total = RandomMoney(random, 50m, 5000m);
            var cash = i % 2 == 0 ? total : 0m;
            var electronic = total - cash;
            var vat = Math.Round(total * 20m / 120m, 2);
            var date = new DateTime(2026, 12, 1).AddHours(i * 9 + random.Next(1, 8));
            var operation = i switch
            {
                2 => "Возврат прихода",
                3 => "Расход",
                _ => "Приход"
            };
            var inn = i % 3 == 0 ? "7701234567" : "770123456789";

            builder.AppendLine(string.Join(';',
                baseFd + i,
                Fpd(random),
                Fn,
                Kkt,
                inn,
                Buyer,
                date.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture),
                operation,
                Money(total),
                Money(cash),
                Money(electronic),
                Money(vat),
                i % 2 == 0 ? "ОСН" : "УСН доход",
                "Плановая выгрузка ОФД"));
        }

        return builder.ToString();
    }

    private static string BuildCsvWarnings()
    {
        // Заголовок с пустой колонкой (позиция 10) и повтором «Сумма» (позиции 9 и 11):
        // структура и обязательные поля в порядке, но есть два предупреждения.
        const string header =
            "НомерФД;ФискальныйПризнак;НомерФН;РегНомерККТ;ИНН;Наименование;ДатаРасчета;ТипОперации;" +
            "Сумма;;Сумма;Наличными;Безналичными;НДС;СНО";

        var builder = new StringBuilder();
        builder.AppendLine(header);
        builder.AppendLine("51021;1212121212;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;10.12.2026 09:15:00;Приход;1540.00;;1540.00;1540.00;0.00;256.67;ОСН");
        builder.AppendLine("51022;1313131313;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;11.12.2026 12:40:10;Приход;2899.90;;2899.90;0.00;2899.90;483.32;УСН доход");
        builder.AppendLine("51023;1414141414;7380440500223344;0001234567890123;770123456789;ИП Иванов;12.12.2026 16:05:33;Возврат прихода;875.50;;875.50;875.50;0.00;145.92;ОСН");

        return builder.ToString();
    }

    private static string BuildCsvErrors()
    {
        var builder = new StringBuilder();
        builder.AppendLine(CsvHeader);
        builder.AppendLine("51001;1111111111;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;10.12.2026 09:15:00;Приход;1540.00;1540.00;0.00;256.67;ОСН;Валидная запись");
        builder.AppendLine(";2222222222;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;10.12.2026 09:47:12;Приход;3899.90;0.00;3899.90;649.98;ОСН;Ошибка: пустой ФД");
        builder.AppendLine("51003;33333;7380440500223344;12345;77012345678;ООО «Ромашка»;32.13.2026;Продажа;12,3abc;0.00;100.00;0.00;ОСН;Ошибка: форматы полей");
        builder.AppendLine("51004;4444444444;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;12.12.2026 18:30:00;Расход;12000.00;2000.00;10000.00;-200.00;ОСН;Ошибка: отрицательный НДС");
        builder.AppendLine("51005;5555555555;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;15.12.2026 11:20:45;Приход;875.50;875.50;0.00;0.00;УСН доход;Валидная запись");
        builder.AppendLine("51006;6666666666;7380440500223344;0001234567890123;7701234567;ООО «Ромашка»;16.12.2026 08:10:00;Приход;1250.00;0.00;1250.00;208.33;ОСН;Ошибка: лишние колонки;лишнее значение");
        return builder.ToString();
    }

    private static string BuildCsvBrokenStructure()
    {
        var builder = new StringBuilder();
        // Нет обязательных колонок ФН, ККТ, ИНН, ДатаРасчета, ТипОперации;
        // пустая колонка и дубль «Сумма».
        builder.AppendLine("НомерФД;ФискальныйПризнак;;Сумма;Сумма;Наименование");
        builder.AppendLine("51001;1111111111;x;1540.00;999.00;ООО «Ромашка»");
        builder.AppendLine("51002;2222222222;x;abc;999.00;ООО «Ромашка»;лишнее");
        builder.AppendLine("51003;3333333333;x;0;999.00;ООО «Ромашка»");
        return builder.ToString();
    }

    private static string BuildRandomCsvWithErrors(int seed)
    {
        var random = new Random(seed);
        var builder = new StringBuilder();
        builder.AppendLine(CsvHeader);

        var baseFd = 52000 + random.Next(1, 500);
        for (var i = 0; i < 5; i++)
        {
            var total = RandomMoney(random, 100m, 8000m);
            var cash = random.Next(2) == 0 ? total : 0m;
            var electronic = total - cash;
            var vat = Math.Round(total * 20m / 120m, 2);
            var date = new DateTime(2026, 12, 1).AddHours(i * 11 + random.Next(1, 9));
            var dateText = date.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);

            if (i == 1)
            {
                // Ошибка: не заполнен обязательный ФД.
                builder.AppendLine(string.Join(';',
                    string.Empty, Fpd(random), Fn, Kkt, "7701234567", "ИП Петров", dateText, "Приход",
                    Money(total), Money(cash), Money(electronic), Money(vat), "ОСН", "Демо: пустой ФД"));
            }
            else if (i == 3)
            {
                // Ошибки: ИНН из 11 цифр и несуществующая дата.
                builder.AppendLine(string.Join(';',
                    baseFd + i, Fpd(random), Fn, Kkt, "77012345678", "ИП Петров", "31.02.2026", "Приход",
                    Money(total), Money(cash), Money(electronic), Money(vat), "ОСН", "Демо: ошибки полей"));
            }
            else
            {
                builder.AppendLine(string.Join(';',
                    baseFd + i, Fpd(random), Fn, Kkt, "7701234567", "ИП Петров", dateText, i == 2 ? "Расход" : "Приход",
                    Money(total), Money(cash), Money(electronic), Money(vat), i % 2 == 0 ? "ОСН" : "УСН доход",
                    "Демо-выгрузка ОФД"));
            }
        }

        return builder.ToString();
    }

    // ---------- XML ----------

    private static string BuildXmlOk(int seed, int minRecords = 3, int maxRecords = 3)
    {
        var random = new Random(seed);
        var builder = new StringBuilder();
        builder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        builder.AppendLine("<Receipts source=\"ОФД «Такском»\" periodFrom=\"2026-12-01\" periodTo=\"2026-12-15\">");

        var count = random.Next(minRecords, maxRecords + 1);
        var baseFd = 52000 + random.Next(1, 500);
        for (var i = 0; i < count; i++)
        {
            var total = RandomMoney(random, 100m, 6000m);
            var cash = i % 2 == 0 ? 0m : total;
            var electronic = total - cash;
            var vat = Math.Round(total * 20m / 120m, 2);
            var date = new DateTime(2026, 12, 13).AddHours(i * 7 + random.Next(1, 6));
            AppendXmlReceipt(
                builder,
                (baseFd + i).ToString(CultureInfo.InvariantCulture),
                Fpd(random),
                Fn,
                "0002234567890456",
                i % 2 == 0 ? "7812345678" : "781234567890",
                "ООО «ТехноСервис»",
                date.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                i == 2 ? "Возврат прихода" : "Приход",
                Money(total),
                Money(cash),
                Money(electronic),
                Money(vat),
                i % 2 == 0 ? "ОСН" : "УСН доход");
        }

        builder.AppendLine("</Receipts>");
        return builder.ToString();
    }

    private static string BuildXmlErrors()
    {
        var builder = new StringBuilder();
        builder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        builder.AppendLine("<Receipts source=\"ОФД «Такском»\" periodFrom=\"2026-12-01\" periodTo=\"2026-12-15\">");

        // Запись 1: пустой ФД, неверные ФПД и дата, нулевая сумма.
        builder.AppendLine("  <Receipt>");
        builder.AppendLine("    <Fd></Fd>");
        builder.AppendLine("    <Fpd>123</Fpd>");
        builder.AppendLine("    <Fn>7380440500334455</Fn>");
        builder.AppendLine("    <KktRegNumber>0002234567890456</KktRegNumber>");
        builder.AppendLine("    <Inn>7812345678</Inn>");
        builder.AppendLine("    <Buyer>ООО «ТехноСервис»</Buyer>");
        builder.AppendLine("    <DateTime>не дата</DateTime>");
        builder.AppendLine("    <Operation>Приход</Operation>");
        builder.AppendLine("    <Total>0</Total>");
        builder.AppendLine("    <Cash>0.00</Cash>");
        builder.AppendLine("    <Electronic>0.00</Electronic>");
        builder.AppendLine("    <Vat>0.00</Vat>");
        builder.AppendLine("    <TaxSystem>ОСН</TaxSystem>");
        builder.AppendLine("  </Receipt>");

        // Запись 2: отсутствует обязательный ИНН, недопустимая операция и отрицательный НДС.
        builder.AppendLine("  <Receipt>");
        builder.AppendLine("    <Fd>52002</Fd>");
        builder.AppendLine("    <Fpd>1020304051</Fpd>");
        builder.AppendLine("    <Fn>7380440500334455</Fn>");
        builder.AppendLine("    <KktRegNumber>0002234567890456</KktRegNumber>");
        builder.AppendLine("    <Buyer>ООО «ТехноСервис»</Buyer>");
        builder.AppendLine("    <DateTime>2026-12-14T16:40:00</DateTime>");
        builder.AppendLine("    <Operation>Продажа</Operation>");
        builder.AppendLine("    <Total>999.90</Total>");
        builder.AppendLine("    <Cash>999.90</Cash>");
        builder.AppendLine("    <Electronic>0.00</Electronic>");
        builder.AppendLine("    <Vat>-5.00</Vat>");
        builder.AppendLine("    <TaxSystem>УСН доход</TaxSystem>");
        builder.AppendLine("  </Receipt>");

        // Запись 3: корректная.
        AppendXmlReceipt(
            builder,
            "52003",
            "1020304052",
            "7380440500334455",
            "0002234567890456",
            "7812345678",
            "ООО «ТехноСервис»",
            "2026-12-15T12:00:00",
            "Возврат прихода",
            "2450.00",
            "0.00",
            "2450.00",
            "408.33",
            "ОСН");

        builder.AppendLine("</Receipts>");
        return builder.ToString();
    }

    private static string BuildXmlMalformed()
    {
        // Намеренно не закрыт корневой элемент — демонстрация структурной ошибки XML.
        var builder = new StringBuilder();
        builder.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        builder.AppendLine("<Receipts source=\"ОФД «Такском»\">");
        builder.AppendLine("  <Receipt>");
        builder.AppendLine("    <Fd>52001</Fd>");
        builder.AppendLine("    <Fpd>1020304050</Fpd>");
        builder.AppendLine("    <Fn>7380440500334455</Fn>");
        builder.AppendLine("    <KktRegNumber>0002234567890456</KktRegNumber>");
        builder.AppendLine("    <Inn>7812345678</Inn>");
        builder.AppendLine("    <DateTime>2026-12-13T10:05:00</DateTime>");
        builder.AppendLine("    <Operation>Приход</Operation>");
        builder.AppendLine("    <Total>2450.00</Total>");
        builder.AppendLine("  </Receipt>");
        return builder.ToString();
    }

    private static void AppendXmlReceipt(
        StringBuilder builder,
        string fd,
        string fpd,
        string fn,
        string kkt,
        string inn,
        string buyer,
        string dateTime,
        string operation,
        string total,
        string cash,
        string electronic,
        string vat,
        string taxSystem)
    {
        builder.AppendLine("  <Receipt>");
        builder.AppendLine($"    <Fd>{fd}</Fd>");
        builder.AppendLine($"    <Fpd>{fpd}</Fpd>");
        builder.AppendLine($"    <Fn>{fn}</Fn>");
        builder.AppendLine($"    <KktRegNumber>{kkt}</KktRegNumber>");
        builder.AppendLine($"    <Inn>{inn}</Inn>");
        builder.AppendLine($"    <Buyer>{buyer}</Buyer>");
        builder.AppendLine($"    <DateTime>{dateTime}</DateTime>");
        builder.AppendLine($"    <Operation>{operation}</Operation>");
        builder.AppendLine($"    <Total>{total}</Total>");
        builder.AppendLine($"    <Cash>{cash}</Cash>");
        builder.AppendLine($"    <Electronic>{electronic}</Electronic>");
        builder.AppendLine($"    <Vat>{vat}</Vat>");
        builder.AppendLine($"    <TaxSystem>{taxSystem}</TaxSystem>");
        builder.AppendLine("  </Receipt>");
    }

    // ---------- Общие помощники ----------

    private static string Fpd(Random random)
    {
        return (1111111111L + random.Next(0, 888888888)).ToString(CultureInfo.InvariantCulture);
    }

    private static decimal RandomMoney(Random random, decimal min, decimal max)
    {
        var value = min + (decimal)random.NextDouble() * (max - min);
        return Math.Round(value, 2);
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}

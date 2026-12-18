# FileCheck — компонент проверки файлов фискальных чеков (WPF, .NET 10)

Функциональный компонент для будущего WPF-приложения **CheckControl**: проверка структуры и обязательных полей выгрузок фискальных чеков в форматах **CSV** и **XML**, хранение истории проверок с замечаниями в локальной базе SQLite и управление профилями и правилами проверки.

Компонент спроектирован для встраивания в общее приложение:

- `FileCheck.Core` — библиотека без зависимостей от WPF: модели, EF Core (SQLite), чтение и проверка CSV/XML, профили и правила, генератор демо-данных.
- `FileCheck.App` — WPF-библиотека компонента: `FileCheckView` (`UserControl`), `FileCheckViewModel`, `RuleEditorWindow`, локальные стили и конвертеры. Не содержит собственного `App.xaml`, не изменяет ресурсы, культуру или обработчики исключений приложения-хоста.
- `FileCheck.Host` — только автономная демонстрационная оболочка для отдельного запуска и проверки. В CheckControl не переносится.

## Возможности

- Проверка структуры и обязательных полей CSV (разделитель `;`, табуляция или `,`; кодировки UTF-8, UTF-16, UTF-32, Windows-1251) и XML.
- Сопоставление русских и английских имён полей (ФД, ФПД, ФН, ККТ, ИНН, дата расчёта, тип операции, сумма и т. д.) по основному имени и синонимам.
- Проверка значений по типу (строка, целое, decimal, дата, ИНН, ФПД, ФН, ККТ), длине, числовому диапазону и шаблону регулярного выражения.
- Два встроенных профиля (CSV и XML) по 13 правил; встроенные профили защищены от изменения и удаления — для собственных наборов полей создаётся копия профиля.
- Четыре вкладки: «Проверки» (история и карточка выбранной проверки), «Замечания» (фильтры по важности, области и поиску), «Профили и правила» (дублирование/удаление профилей, добавление/изменение/удаление правил, чекбоксы «Вкл.» и «Обяз.»), «Схема данных» (дерево по метаданным EF Core).
- Защита от гигантских файлов и объёмов замечаний: файлы больше 100 МБ не проверяются, на проверку сохраняется не более 5000 замечаний (счётчики учитывают все).
- Демо-данные: первичный набор из 7 проверок в пустой БД; кнопка «Демо-данные» добавляет ещё 2 проверки.
- Перетаскивание файлов в область компонента, горячие клавиши `Ctrl+O` и `F5`, двойной клик по строке проверки открывает её замечания.

## Структура решения

```
FileCheck.slnx
docs/schema.sql                          DDL, сгенерированный EF Core
src/
  FileCheck.Core/                        библиотека без WPF: модели, EF Core, проверка файлов
    Models/                              ValidationProfile, ValidationRule, ValidationRun, ValidationIssue, перечисления, DisplayText
    Data/                                FileCheckDbContext, фабрика контекста, BuiltInProfiles, DbInitializer
    Validation/                          FieldMatcher, TextFileDecoder, ValueParsers, CsvFileReader, XmlFileReader,
                                         FieldValueValidator, IssueCollector, FileValidator, ValidationService
    Profiles/                            ProfileService: профили, правила, нормализация
    Demo/                                DemoDataGenerator: демо-файлы и их проверка
  FileCheck.App/                         WPF-библиотека компонента (net10.0-windows)
    FileCheckOptions.cs                  настройки подключения для хоста
    FileCheckBootstrapper.cs             точка входа: CreateView / CreateViewModel
    Themes/Styles.xaml                   палитра и стили (подключаются локально во View и окне правил)
    Views/FileCheckView.xaml(.cs)        UserControl компонента, 4 вкладки
    Views/RuleEditorWindow.xaml(.cs)     модальное окно создания/изменения правила
    ViewModels/                          FileCheckViewModel, FilterOptions, RuleItemViewModel, SchemaNodes
    Infrastructure/                      ObservableObject, RelayCommand, AsyncRelayCommand, конвертеры
    Services/                            IDialogService, WpfDialogService
  FileCheck.Host/                        демо-хост для автономного запуска (не часть CheckControl)
    App.xaml(.cs)                        минимальная оболочка: окно + FileCheckView, режим --self-test
    Samples/                             6 примеров CSV и XML
```

## Запуск демо-хоста

Требования: Windows, .NET SDK 10.0, доступ к NuGet (пакет `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16).

```powershell
dotnet build FileCheck.slnx
dotnet run --project src/FileCheck.Host
```

Собранный демо-хост: `src/FileCheck.Host/bin/Debug/net10.0-windows/FileCheck.exe`.

Служебный режим для дымового теста — открыть окно, дождаться инициализации (загружены проверки, оба встроенных профиля и 4 таблицы схемы) и закрыться с кодом 0 (код 2 — данные не загружены, 1 — ошибка запуска):

```powershell
src\FileCheck.Host\bin\Debug\net10.0-windows\FileCheck.exe --self-test
```

## Интеграция в CheckControl

Компонент подключается ссылкой на проект `src/FileCheck.App/FileCheck.App.csproj` (Core подтянется транзитивно). Проект `FileCheck.Host` в решение CheckControl добавлять не нужно.

Минимальное встраивание:

```csharp
using FileCheck.App;

var options = new FileCheckOptions
{
    DatabasePath = Path.Combine(dataDirectory, "FileCheck", "filecheck.db"),
    SamplesDirectory = samplesDirectory,       // необязательно
    EnsureDatabaseCreated = true,              // false — если CheckControl уже создал схему БД
    SeedBuiltInProfiles = true,                // добавлять встроенные профили, если их нет
    SeedDemoOnFirstRun = false                 // демо-данные в продукте не нужны (значение по умолчанию)
};

FileCheckView view = FileCheckBootstrapper.CreateView(options);
// view можно поместить в TabItem.Content, ContentControl.Content, Grid.Children и т. п.
```

Для DI-сценария (свой контекст, свои диалоги, собственный владелец окон):

```csharp
using FileCheck.App.Services;
using FileCheck.App.ViewModels;
using FileCheck.App.Views;
using FileCheck.Core.Data;

var viewModel = new FileCheckViewModel(
    dbContextFactory,       // IDbContextFactory<FileCheckDbContext>
    dialogService,          // IDialogService (например, new WpfDialogService(() => hostWindow))
    dbPath,
    samplesDirectory,
    demoDirectory);         // каталог демо-файлов (по умолчанию <папка БД>\demo)
var view = new FileCheckView(viewModel);
```

Если компонент размещён не в `Application.Current.MainWindow`, владельца диалогов можно задать явно: `new WpfDialogService(() => Window.GetWindow(hostElement))`. При `EnsureDatabaseCreated = false` бутстраппер не создаёт схему и не наполняет демо-данные: CheckControl должен подготовить таблицы до создания ViewModel (при `SeedBuiltInProfiles = true` встроенные профили будут добавлены в существующую БД).

Также можно передать готовые `FileCheckOptions.DbContextFactory` и `FileCheckOptions.DialogService` в `FileCheckBootstrapper.CreateViewModel/CreateView`.

Серверную логику можно использовать без WPF и без ViewModel:

```csharp
using FileCheck.Core.Profiles;
using FileCheck.Core.Validation;

var result = new ValidationService(factory).CheckFile(path, profileId); // сохраняет проверку в БД
var profiles = new ProfileService(factory).GetProfiles();               // профили с правилами
```

### Правила совместимости

- **Нет своего `Application`.** В `FileCheck.App` отсутствуют `App.xaml` и класс `App`; компонент не перехватывает `DispatcherUnhandledException` и не управляет `ShutdownMode`.
- **Нет глобальных ресурсов.** `Themes/Styles.xaml` и конвертеры подключаются в `FileCheckView.Resources` и `RuleEditorWindow.Resources`, поэтому не конфликтуют с ключами ресурсов CheckControl и других модулей.
- **Нет изменения культуры.** Компонент не меняет `CultureInfo.DefaultThreadCurrentCulture` и `FrameworkElement.LanguageProperty`. Представление и окно правил используют `Language="ru-RU"`, а модели форматируют даты и числа через `DisplayText.Culture` (ru-RU), поэтому вид не зависит от культуры хоста.
- **Уникальные имена типов.** Публичные типы компонента имеют префикс `FileCheck`, исключая коллизии с типами других модулей.
- **Изолированная БД.** По умолчанию компонент использует отдельный файл `%LOCALAPPDATA%\FileCheck\filecheck.db`; таблицы `ValidationProfiles`, `ValidationRules`, `ValidationRuns`, `ValidationIssues` не пересекаются с таблицами CheckControl. При передаче собственной `IDbContextFactory<FileCheckDbContext>` хост отвечает за отсутствие конфликтов имён таблиц в общей БД.
- **Собственный `UserControl`.** `FileCheckView` не ссылается на `Application.Current.MainWindow` (кроме определения владельца стандартных диалогов в `WpfDialogService`) и принимает `FileCheckViewModel` через конструктор; `DataContext` задаётся самим представлением.
- **Настройки по умолчанию безопасны для продукта.** `SeedDemoOnFirstRun` по умолчанию `false`; демо-режим включает только `FileCheck.Host`.

## База данных

Файл БД: `%LocalAppData%\FileCheck\filecheck.db` (SQLite). Схема создаётся через `Database.EnsureCreated()` при запуске; актуальный DDL лежит в [`docs/schema.sql`](docs/schema.sql).

```mermaid
erDiagram
    ValidationProfiles ||--o{ ValidationRules : "1 : N  ProfileId (CASCADE)"
    ValidationProfiles |o--o{ ValidationRuns : "0..1 : N  ProfileId (SET NULL)"
    ValidationRuns ||--o{ ValidationIssues : "1 : N  RunId (CASCADE)"

    ValidationProfiles {
        int Id PK
        string Name "UNIQUE"
        string Format "Csv | Xml"
        string RecordElements "nullable, имена элементов записей XML"
        string Description "nullable"
        bool IsBuiltIn
        datetime CreatedAt
        datetime UpdatedAt
    }

    ValidationRules {
        int Id PK
        int ProfileId FK
        string FieldName "поле CSV или элемент/атрибут/путь XML"
        string Title
        string Aliases "nullable, синонимы через ;"
        string DataType "String | Integer | Decimal | Date | Inn | Fpd | Fn | Kkt"
        bool IsRequired
        bool IsEnabled
        int MinLength "nullable"
        int MaxLength "nullable"
        string Pattern "nullable"
        decimal MinValue "nullable"
        decimal MaxValue "nullable"
        int SortOrder
        string Comment "nullable"
    }

    ValidationRuns {
        int Id PK
        string FileName
        string FilePath "nullable"
        string Format "Csv | Xml"
        int FileSizeBytes
        string FileHash "SHA-256"
        datetime CheckedAt
        int ProfileId FK "nullable"
        string ProfileName "имя на момент проверки"
        int RuleCount "включённых правил"
        bool StructureValid
        string StructureSummary "nullable"
        string ErrorMessage "nullable"
        int TotalRecords
        int ValidRecords
        int WarningRecords
        int ErrorRecords
        int ErrorsCount
        int WarningsCount
        string Status "Passed | PassedWithWarnings | Failed"
    }

    ValidationIssues {
        int Id PK
        int RunId FK
        string Severity "Error | Warning"
        string Scope "Structure | Header | Record"
        string Code
        int RecordNumber "nullable"
        int LineNumber "nullable"
        string FieldName "nullable"
        string Value "nullable"
        string Message
        int SortOrder
    }
```

### Назначение таблиц

| Таблица | Назначение | Ключевые особенности |
|---|---|---|
| `ValidationProfiles` | Профиль проверки: набор правил для файлов одного формата | Уникальное имя (`UX_ValidationProfiles_Name`), формат, элементы записей XML, описание, признак встроенного профиля; встроенные профили защищены от изменения и удаления |
| `ValidationRules` | Правило проверки одного поля в профиле | `ProfileId → ValidationProfiles.Id` с `ON DELETE CASCADE`; поле, название, синонимы, тип, флаги обязательности/включения, ограничения длины, диапазон, шаблон, порядок |
| `ValidationRuns` | История проверок: один проверенный файл | `ProfileId → ValidationProfiles.Id` с `ON DELETE SET NULL`; имя профиля сохраняется в `ProfileName`; размер, SHA-256, сводка структуры, счётчики записей и замечаний, статус |
| `ValidationIssues` | Замечания проверки | `RunId → ValidationRuns.Id` с `ON DELETE CASCADE`; важность, область, код, запись/строка, поле, значение, текст |

Перечисления (`Format`, `DataType`, `Severity`, `Scope`, `Status`) хранятся в БД строками. Денежные значения (`decimal`) в SQLite сохраняются как `TEXT`. При удалении проверки её замечания удаляются каскадно; при удалении пользовательского профиля его правила удаляются каскадно, а история проверок сохраняется с `ProfileId = NULL`. Кнопка «Очистить базу» очищает только историю проверок и замечания — профили и правила остаются.

## Форматы проверяемых файлов

Формат определяется по расширению: `.xml` — XML; `.csv`, `.txt`, `.tsv` — CSV; для прочих расширений — по первому значимому символу содержимого (`<` — XML, иначе CSV). Если формат файла не совпадает с форматом выбранного профиля, файл не найден или превышает 100 МБ, проверка помечается как невыполненная (`ValidationResult.Completed = false`) и в БД не сохраняется.

### CSV

- Первая непустая строка — заголовки; каждая следующая непустая строка — запись (чек). Полностью пустые строки пропускаются.
- Разделитель определяется автоматически по первой непустой строке: `;`, табуляция или `,`.
- Поддерживаются кавычки, удвоенные кавычки внутри значений и многострочные значения в кавычках. Незакрытая кавычка — ошибка `CSV_INVALID`.
- Кодировка: BOM UTF-8 / UTF-16 / UTF-32, иначе строгий UTF-8, при ошибке — Windows-1251. Нулевые символы в тексте — ошибка `FILE_BINARY`.
- Заголовок сопоставляется с правилами по имени колонки и синонимам (без учёта регистра, пробелов, знаков и `ё/е`). Для каждого правила берётся первая подходящая колонка.
- Пустые колонки заголовка и повторяющиеся имена — предупреждения (`HEADER_EMPTY_COLUMN`, `HEADER_DUPLICATE`).
- Если в строке меньше колонок, чем в заголовке, недостающие значения считаются пустыми; лишние значения игнорируются — выдаётся ошибка `ROW_COLUMN_COUNT`.
- Если обязательная колонка отсутствует в заголовке, выдаётся одна ошибка `HEADER_REQUIRED_MISSING` на уровне заголовка, а не по замечанию в каждой строке.
- Если файл состоит только из заголовка, это ошибка структуры `CSV_NO_RECORDS`.
- Примеры: [`src/FileCheck.Host/Samples/receipts_ok.csv`](src/FileCheck.Host/Samples/receipts_ok.csv), [`receipts_warnings.csv`](src/FileCheck.Host/Samples/receipts_warnings.csv), [`receipts_errors.csv`](src/FileCheck.Host/Samples/receipts_errors.csv), [`receipts_broken_structure.csv`](src/FileCheck.Host/Samples/receipts_broken_structure.csv).

### XML

- Записи — элементы с именами `Receipt`, `Чек`, `Document`, `Документ`, `Check`, `FiscalDocument`, `ФискальныйДокумент` (без учёта регистра). Список можно переопределить в поле профиля `RecordElements` (через запятую).
- Если элементы записей не найдены, записями считаются дочерние элементы-контейнеры корня, а при их отсутствии — сам корень (если он не пуст). Пустой/некорректный XML — ошибки `XML_MALFORMED`, `XML_ROOT_MISSING` или `XML_RECORDS_NOT_FOUND`.
- DTD запрещены (`DtdProcessing.Prohibit`, `XmlResolver = null`).
- Поля записи: атрибуты самой записи (например, `Fd="52001"`), вложенные элементы-листья через путь (`Requisites.Total`) и атрибуты вложенных элементов через `path@attr`. Простое имя правила сравнивается с локальным именем элемента/атрибута, имя с точкой или `@` — с полным путём (`Requisites.Total`, `@Fd`).
- Пустое значение в записи — ошибка `FIELD_EMPTY` для обязательного поля; отсутствие обязательного поля в отдельной записи — `FIELD_MISSING`.
- Если обязательное поле отсутствует **во всех** записях XML, выдаётся одно замечание `HEADER_REQUIRED_MISSING` на уровне полей, а не по замечанию на каждую запись. Необязательное поле, отсутствующее во всех записях, не проверяется.
- Примеры: [`src/FileCheck.Host/Samples/ofd_export_ok.xml`](src/FileCheck.Host/Samples/ofd_export_ok.xml), [`ofd_export_errors.xml`](src/FileCheck.Host/Samples/ofd_export_errors.xml).

### Сопоставление полей

Имена нормализуются: нижний регистр, удаляются пробелы и знаки, `ё → е`. Распознаются русские и английские варианты:

| Поле (CSV / XML) | Примеры имён и синонимов |
|---|---|
| `НомерФД` / `Fd` | `ФД`, `НомерФД`, `Номер документа`, `FD`, `Fd`, `FiscalDocumentNumber` |
| `ФискальныйПризнак` / `Fpd` | `ФПД`, `ФискальныйПризнак`, `Фискальный признак`, `FPD`, `FiscalSign` |
| `НомерФН` / `Fn` | `ФН`, `НомерФН`, `Номер фискального накопителя`, `FN`, `FiscalDriveNumber` |
| `РегНомерККТ` / `KktRegNumber` | `ККТ`, `РегНомер`, `Рег. номер ККТ`, `РегНомерККТ`, `KKT`, `KktRegNumber` |
| `ИНН` / `Inn` | `ИНН`, `ИНН пользователя`, `INN`, `Inn`, `TaxpayerInn` |
| `Наименование` / `Buyer` | `Наименование`, `Покупатель`, `Name`, `Buyer`, `TaxpayerName` |
| `ДатаРасчета` / `DateTime` | `Дата`, `Дата расчёта`, `Дата расчета`, `DateTime`, `ReceiptDate` |
| `ТипОперации` / `Operation` | `Тип`, `Тип операции`, `Признак расчёта`, `Operation`, `OperationType` |
| `Сумма` / `Total` | `Сумма`, `Сумма расчёта`, `Итог`, `Sum`, `Total` |
| `Наличными` / `Cash` | `Наличными`, `Наличные`, `Cash`, `CashSum` |
| `Безналичными` / `Electronic` | `Безналичными`, `Безнал`, `Электронными`, `Electronic` |
| `НДС` / `Vat` | `НДС`, `Сумма НДС`, `VAT`, `Vat`, `VatSum` |
| `СНО` / `TaxSystem` | `СНО`, `Система налогообложения`, `TaxSystem`, `TaxationSystem` |

### Разбор значений

- **Целые** (`Integer`) — цифры со знаком по правилам `long` (инвариантная культура). Пустое значение обязательно только при `IsRequired`.
- **Суммы** (`Decimal`) — `1234.56`, `1234,56`, `1 234,56`, `1,234.56`, `1 234.56`, с `₽`, `руб.`, `RUB` и без них; пробелы и неразрывные пробелы удаляются.
- **Даты** (`Date`) — `dd.MM.yyyy[ HH:mm[:ss]]`, `d.M.yyyy`, `yyyy-MM-dd[THH:mm[:ss]]`, `yyyy-MM-dd HH:mm[:ss]`, `dd/MM/yyyy`, `MM/dd/yyyy` (с временем и без), а также дополнительные варианты через `ru-RU` / инвариантную культуру.
- **ИНН** — ровно 10 или 12 ASCII-цифр; **ФПД** — ровно 10 цифр; **ФН** — 10–16 цифр; **рег. № ККТ** — 14–16 цифр.
- **Строка** (`String`) — проверяются обязательность, длина (`MinLength`/`MaxLength` по числу символов после обрезки пробелов по краям) и шаблон.
- **Диапазон** (`MinValue`/`MaxValue`) применяется к числовым значениям `Integer` и `Decimal`.
- **Шаблон** (`Pattern`) проверяется по значению целиком через `Regex.IsMatch` (обычно с якорями `^...$`); таймаут — 1 секунда. Некорректный шаблон или таймаут дают `FIELD_PATTERN_INVALID` / `FIELD_PATTERN_TIMEOUT`.
- На одно поле записи выдаётся не более одного замечания — первого по порядку проверок: пустое значение → длина → тип → диапазон → шаблон.

## Профили и правила

Встроенные профили (`IsBuiltIn = true`) создаются при инициализации БД. Их нельзя изменить или удалить: попытка приводит к `InvalidOperationException` в `ProfileService`, а в интерфейсе — к пояснению. Кнопка «Дублировать профиль» создаёт редактируемую копию с именем «… (копия)» и всеми правилами.

| Правило CSV (`FieldName`) | Название | Тип | Обязательное | Ограничения |
|---|---|---|---|---|
| `НомерФД` | Номер фискального документа (ФД) | целое | да | от 1 до 999 999 999 |
| `ФискальныйПризнак` | Фискальный признак документа (ФПД) | ФПД | да | 10 цифр |
| `НомерФН` | Номер фискального накопителя (ФН) | ФН | да | 10–16 цифр |
| `РегНомерККТ` | Регистрационный номер ККТ | ККТ | да | 14–16 цифр |
| `ИНН` | ИНН пользователя | ИНН | да | 10 или 12 цифр |
| `Наименование` | Наименование пользователя (организации) | строка | нет | длина до 300 |
| `ДатаРасчета` | Дата и время расчёта | дата / дата-время | да | — |
| `ТипОперации` | Тип операции (признак расчёта) | строка | да | шаблон допустимых операций |
| `Сумма` | Итоговая сумма расчёта | decimal | да | от 0,01 до 999 999 999 999 |
| `Наличными` | Сумма наличными | decimal | нет | от 0 до 999 999 999 999 |
| `Безналичными` | Сумма безналичными | decimal | нет | от 0 до 999 999 999 999 |
| `НДС` | Сумма НДС | decimal | нет | от 0 до 999 999 999 999 |
| `СНО` | Система налогообложения | строка | нет | длина до 100 |

Встроенный XML-профиль содержит те же 13 правил с полями `Fd`, `Fpd`, `Fn`, `KktRegNumber`, `Inn`, `Buyer`, `DateTime`, `Operation`, `Total`, `Cash`, `Electronic`, `Vat`, `TaxSystem` и теми же типами и ограничениями. Шаблон типа операции допускает (без учёта регистра): `Приход`, `Возврат прихода` (и краткий вариант `Возврат приход`), `Расход`, `Возврат расхода`, `Income`, `Expense`, `Income refund`, `Expense refund`, а также коды `1`–`4`.

Шаблон типа операции: `(?i)^(приход|возврат[ ]?прихода?|расход|возврат[ ]?расхода?|income|expense|income[ ]?refund|expense[ ]?refund|[1-4])$`.

### Редактирование правил

- На вкладке «Профили и правила» слева расположен список профилей, справа — таблица правил выбранного профиля.
- Добавление и изменение правила открывает модальное окно `RuleEditorWindow`: поле в файле, название, тип данных, синонимы, флаги «Обязательное поле» и «Правило включено», минимальная/максимальная длина, диапазон значений, шаблон регулярного выражения, комментарий.
- Проверка и нормализация выполняются в `ProfileService.NormalizeDraft` (обязательные поле и название, длины, корректность regex, `MinLength ≤ MaxLength`, `MinValue ≤ MaxValue`); текст ошибки выводится в окне.
- Чекбоксы «Вкл.» и «Обяз.» в таблице правил сохраняются сразу через `ProfileService.SetRuleFlags` (для пользовательских профилей).
- Двойной клик по строке правила открывает окно изменения; двойной клик по строке проверки — переходит к её замечаниям.
- При проверке файла используются только включённые правила (`IsEnabled = true`).

## Вкладки компонента

- **Проверки** — таблица истории (№, файл, формат, профиль, дата, записи, ошибки, предупреждения, статус, размер) и карточка выбранной проверки: профиль, формат, размер, время, число правил, SHA-256, путь, структура, сводка структуры, счётчики записей, ошибок и предупреждений, структурные ошибки, кнопки «Показать замечания» и «Удалить проверку».
- **Замечания** — заголовок выбранной проверки, фильтры «Важность» (все / только ошибки / только предупреждения), «Область» (все / структура файла / заголовок-поля / записи), строка поиска по коду, тексту, полю, значению, месту, важности и области, кнопка «Сбросить». Таблица: важность, область, код, запись, строка, поле, значение, текст замечания.
- **Профили и правила** — список профилей с форматом и признаком встроенного, кнопки «Дублировать профиль» и «Удалить профиль» (только для пользовательских), таблица правил с чекбоксами «Вкл.» и «Обяз.», кнопки «Добавить правило», «Изменить», «Удалить».
- **Схема данных** — дерево таблиц, колонок, индексов и связей, построенное по метаданным EF Core, и пояснение с диаграммой связей.

Шапка содержит выбор профиля (ComboBox) и кнопки «Проверить файл» (`Ctrl+O`), «Демо-данные», «Обновить» (`F5`). Сводные карточки: «Проверок», «Пройдено», «С предупреждениями», «Не пройдено», «Ошибок / предупреждений». Строка состояния показывает последнее сообщение, путь к БД, кнопки «Открыть папку» и «Очистить базу».

## Статусы и коды замечаний

Итоговый статус проверки (`ValidationRun.Status`):

- `Passed` — структура корректна, ошибок и предупреждений нет;
- `PassedWithWarnings` — ошибок нет, есть только предупреждения;
- `Failed` — есть хотя бы одна ошибка или нарушена структура файла.

Запись считается «без замечаний», если в ней нет замечаний; «с предупреждениями» — если в ней есть только предупреждения; «с ошибками» — если в ней есть хотя бы одна ошибка. Замечания уровня заголовка/структуры не увеличивают счётчики записей.

| Код | Важность | Область | Когда возникает |
|---|---|---|---|
| `FILE_EMPTY` | Ошибка | Структура | Файл пуст (0 байт) |
| `FILE_BINARY` | Ошибка | Структура | В тексте есть нулевые символы (двоичные данные) |
| `CSV_HEADER_MISSING` | Ошибка | Структура | Не найдена непустая строка заголовков CSV |
| `CSV_INVALID` | Ошибка | Структура | Некорректный CSV (например, незакрытая кавычка) |
| `CSV_NO_RECORDS` | Ошибка | Структура | В CSV нет ни одной записи данных |
| `XML_MALFORMED` | Ошибка | Структура | Некорректный XML (не закрыт элемент и т. п.) |
| `XML_ROOT_MISSING` | Ошибка | Структура | В XML-документе нет корневого элемента |
| `XML_RECORDS_NOT_FOUND` | Ошибка | Структура | Не найдены записи и корень не содержит элементов |
| `HEADER_EMPTY_COLUMN` | Предупреждение | Заголовок / поля | Колонка CSV не имеет имени (не участвует в проверке) |
| `HEADER_DUPLICATE` | Предупреждение | Заголовок / поля | Имя колонки CSV повторяется (используется первая) |
| `HEADER_REQUIRED_MISSING` | Ошибка | Заголовок / поля | Обязательная колонка отсутствует в заголовке CSV или обязательное поле отсутствует во всех записях XML |
| `ROW_COLUMN_COUNT` | Ошибка | Запись | Число колонок в строке CSV не совпадает с заголовком |
| `FIELD_MISSING` | Ошибка | Запись | В записи XML отсутствует обязательное поле (правило присутствует хотя бы в одной записи) |
| `FIELD_EMPTY` | Ошибка | Запись | Не заполнено обязательное поле (пустое значение) |
| `FIELD_TYPE` | Ошибка | Запись | Значение не соответствует типу правила (целое, decimal, дата, ИНН, ФПД, ФН, ККТ) |
| `FIELD_LENGTH` | Ошибка | Запись | Длина значения не соответствует `MinLength`/`MaxLength` |
| `FIELD_RANGE` | Ошибка | Запись | Числовое значение вне `MinValue`/`MaxValue` |
| `FIELD_PATTERN` | Ошибка | Запись | Значение не соответствует шаблону `Pattern` |
| `FIELD_PATTERN_INVALID` | Ошибка | Запись | В правиле некорректный шаблон регулярного выражения |
| `FIELD_PATTERN_TIMEOUT` | Ошибка | Запись | Проверка шаблона превысила таймаут 1 с |
| `ISSUES_TRUNCATED` | Предупреждение | Структура | Замечаний больше 5000: сохранены первые 5000, счётчики учитывают все |

## Демо-данные и примеры

При первом запуске демо-хоста (пустая БД, `SeedDemoOnFirstRun = true`) `DbInitializer` создаёт 7 проверок; демонстрационные файлы записываются в `<папка БД>\demo` (по умолчанию `%LocalAppData%\FileCheck\demo`) и проверяются штатным `ValidationService`:

| Файл | Формат | Результат |
|---|---|---|
| `receipts_2026_12_ok.csv` | CSV | `Passed`, 5 записей |
| `receipts_2026_12_warnings.csv` | CSV | `PassedWithWarnings`, 3 записи, 2 предупреждения (пустая колонка и дубль «Сумма») |
| `receipts_2026_12_errors.csv` | CSV | `Failed`, 6 записей (4 с ошибками), 9 ошибок |
| `receipts_structure_broken.csv` | CSV | `Failed`, 3 записи (2 с ошибками), 8 ошибок + 2 предупреждения |
| `ofd_export_2026_12_ok.xml` | XML | `Passed`, 3 записи |
| `ofd_export_2026_12_errors.xml` | XML | `Failed`, 3 записи (2 с ошибками), 7 ошибок |
| `ofd_export_malformed.xml` | XML | `Failed`, ошибка структуры `XML_MALFORMED` |

Кнопка «Демо-данные» генерирует ещё 2 проверки с уникальными именами файлов: CSV со случайными данными и ошибками в записях (`receipts_demo_<метка>.csv`) и корректный XML (`ofd_export_demo_<метка>.xml`).

Примеры в `src/FileCheck.Host/Samples` (открываются из диалога выбора файла; ожидаемые результаты проверены):

| Файл | Профиль | Ожидаемый результат |
|---|---|---|
| `receipts_ok.csv` | CSV | `Passed`, 4 записи |
| `receipts_warnings.csv` | CSV | `PassedWithWarnings`, 3 записи, 2 предупреждения (`HEADER_EMPTY_COLUMN`, `HEADER_DUPLICATE`) |
| `receipts_errors.csv` | CSV | `Failed`, 6 записей, 9 ошибок (`FIELD_EMPTY`, `FIELD_TYPE`, `FIELD_PATTERN`, `FIELD_RANGE`, `ROW_COLUMN_COUNT`) |
| `receipts_broken_structure.csv` | CSV | `Failed`, 3 записи, 8 ошибок + 2 предупреждения (`HEADER_REQUIRED_MISSING` ×5, `ROW_COLUMN_COUNT`, `FIELD_TYPE`, `FIELD_RANGE`) |
| `ofd_export_ok.xml` | XML | `Passed`, 3 записи (атрибуты `Fd`, `Fpd`, `Fn`, `KktRegNumber`, `Inn` и вложенный путь `Requisites.Total`) |
| `ofd_export_errors.xml` | XML | `Failed`, 3 записи, 7 ошибок (`FIELD_EMPTY`, `FIELD_TYPE`, `FIELD_RANGE`, `FIELD_MISSING`, `FIELD_PATTERN`) |

## Архитектурные заметки

- MVVM без сторонних библиотек: `ObservableObject`, `RelayCommand`/`AsyncRelayCommand`, `IDialogService`/`WpfDialogService`, конвертеры значения в `Infrastructure/Converters.cs`.
- Вся логика проверки не зависит от WPF и находится в `FileCheck.Core`; `FileCheck.App` только отображает данные и вызывает `ValidationService`/`ProfileService`.
- Вкладка «Схема данных» не содержит ручного описания таблиц: дерево строится из `FileCheckDbContext.Model` (таблицы, колонки, индексы, внешние ключи), поэтому всегда соответствует текущей модели EF Core.
- Удаление проверки каскадно удаляет её замечания; удаление пользовательского профиля каскадно удаляет его правила и сбрасывает `ProfileId` у истории проверок; кнопка «Очистить базу» очищает только проверки и замечания.
- `FileCheckBootstrapper.CreateViewModel` по умолчанию использует `%LOCALAPPDATA%\FileCheck\filecheck.db`; каталог демо-файлов по умолчанию — `demo` рядом с файлом БД.
- Служебный режим `--self-test` реализован в демо-хосте и используется для автоматической проверки запуска WPF-окна в CI/скриптах.

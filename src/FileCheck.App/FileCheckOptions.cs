using System.IO;
using FileCheck.App.Services;
using FileCheck.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.App;

/// <summary>
/// Параметры подключения компонента проверки файлов. Хост-приложение (CheckControl)
/// может переопределить путь к БД, каталоги примеров/демо, фабрику контекста и сервис диалогов.
/// Все значения по умолчанию рассчитаны на автономный запуск.
/// </summary>
public sealed class FileCheckOptions
{
    /// <summary>Путь к файлу SQLite. Используется также для отображения в строке состояния.</summary>
    public string DatabasePath { get; set; } = DefaultDatabasePath;

    /// <summary>Каталог с примерами файлов для начальной папки диалога выбора файлов.</summary>
    public string SamplesDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "Samples");

    /// <summary>
    /// Каталог для демонстрационных файлов. Если не задан — подкаталог <c>demo</c>
    /// рядом с файлом БД.
    /// </summary>
    public string? DemoDirectory { get; set; }

    /// <summary>
    /// Создавать схему БД (EnsureCreated) и при необходимости наполнять демо-данными при создании ViewModel.
    /// Установите <c>false</c>, если CheckControl сам управляет схемой и миграциями.
    /// </summary>
    public bool EnsureDatabaseCreated { get; set; } = true;

    /// <summary>
    /// Добавлять встроенные профили проверки, если их ещё нет в БД.
    /// Можно отключить, если CheckControl поставляет собственные профили.
    /// </summary>
    public bool SeedBuiltInProfiles { get; set; } = true;

    /// <summary>
    /// Выполнять демонстрационные проверки в пустой БД. По умолчанию выключено:
    /// демо-режим включает только автономный демонстрационный хост.
    /// </summary>
    public bool SeedDemoOnFirstRun { get; set; }

    /// <summary>
    /// Готовая фабрика контекста БД (например, из DI CheckControl). Если не задана,
    /// компонент создаёт собственный SQLite-контекст по <see cref="DatabasePath"/>.
    /// </summary>
    public IDbContextFactory<FileCheckDbContext>? DbContextFactory { get; set; }

    /// <summary>Реализация диалогов. По умолчанию — стандартные WPF-диалоги.</summary>
    public IDialogService? DialogService { get; set; }

    /// <summary>Путь по умолчанию: %LOCALAPPDATA%\FileCheck\filecheck.db.</summary>
    public static string DefaultDatabasePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FileCheck",
        "filecheck.db");

    /// <summary>Каталог демонстрационных файлов с учётом настроек.</summary>
    public string ResolveDemoDirectory()
    {
        if (!string.IsNullOrWhiteSpace(DemoDirectory))
        {
            return DemoDirectory;
        }

        var databaseDirectory = Path.GetDirectoryName(Path.GetFullPath(DatabasePath));
        return Path.Combine(
            string.IsNullOrEmpty(databaseDirectory) ? AppContext.BaseDirectory : databaseDirectory,
            "demo");
    }
}

using System.IO;
using FileCheck.App.Services;
using FileCheck.App.ViewModels;
using FileCheck.App.Views;
using FileCheck.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.App;

/// <summary>
/// Точка входа компонента для встраивания в CheckControl или другое WPF-приложение.
/// Не использует <see cref="System.Windows.Application"/>, глобальные ресурсы и культуру.
/// </summary>
public static class FileCheckBootstrapper
{
    /// <summary>
    /// Создаёт ViewModel компонента, при необходимости инициализируя схему БД,
    /// встроенные профили и демонстрационные проверки.
    /// </summary>
    public static FileCheckViewModel CreateViewModel(FileCheckOptions? options = null)
    {
        options ??= new FileCheckOptions();

        var factory = options.DbContextFactory ?? CreateSqliteFactory(options.DatabasePath);
        var demoDirectory = options.ResolveDemoDirectory();

        if (options.EnsureDatabaseCreated)
        {
            if (options.DbContextFactory is null)
            {
                EnsureDatabaseDirectory(options.DatabasePath);
            }

            using var db = factory.CreateDbContext();
            DbInitializer.Initialize(
                db,
                factory,
                demoDirectory,
                seedDemo: options.SeedDemoOnFirstRun,
                seedBuiltInProfiles: options.SeedBuiltInProfiles);
        }
        else if (options.SeedBuiltInProfiles)
        {
            DbInitializer.EnsureBuiltInProfiles(factory);
        }

        var dialogs = options.DialogService ?? new WpfDialogService();
        return new FileCheckViewModel(
            factory,
            dialogs,
            options.DatabasePath,
            options.SamplesDirectory,
            demoDirectory);
    }

    /// <summary>
    /// Создаёт готовое представление компонента для вставки в контейнер CheckControl
    /// (например, <c>TabItem.Content</c>, <c>ContentControl.Content</c> или <c>Grid.Children</c>).
    /// </summary>
    public static FileCheckView CreateView(FileCheckOptions? options = null)
    {
        return new FileCheckView(CreateViewModel(options));
    }

    private static IDbContextFactory<FileCheckDbContext> CreateSqliteFactory(string databasePath)
    {
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            throw new ArgumentException(
                "Не задан путь к базе данных FileCheck (FileCheckOptions.DatabasePath).",
                nameof(databasePath));
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();

        var dbOptions = new DbContextOptionsBuilder<FileCheckDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new FileCheckDbContextFactory(dbOptions);
    }

    private static void EnsureDatabaseDirectory(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}

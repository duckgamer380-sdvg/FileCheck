using FileCheck.Core.Demo;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.Core.Data;

/// <summary>Создание схемы БД, встроенных профилей и демонстрационных проверок.</summary>
public static class DbInitializer
{
    /// <summary>Создаёт файл БД и таблицы, если их ещё нет.</summary>
    public static void EnsureSchema(FileCheckDbContext db)
    {
        db.Database.EnsureCreated();
    }

    /// <summary>
    /// Создаёт схему, добавляет встроенные профили (если их нет) и, если проверок ещё нет
    /// и <paramref name="seedDemo"/> = true, выполняет демонстрационные проверки файлов.
    /// </summary>
    public static void Initialize(
        FileCheckDbContext db,
        IDbContextFactory<FileCheckDbContext> factory,
        string demoDirectory,
        bool seedDemo = true,
        bool seedBuiltInProfiles = true)
    {
        EnsureSchema(db);

        if (seedBuiltInProfiles)
        {
            BuiltInProfiles.EnsureSeeded(db);
        }

        if (!seedDemo || db.Runs.Any())
        {
            return;
        }

        var generator = new DemoDataGenerator(factory, demoDirectory);
        generator.GenerateInitial();
    }

    /// <summary>Добавляет встроенные профили в уже существующую БД (идемпотентно).</summary>
    public static int EnsureBuiltInProfiles(IDbContextFactory<FileCheckDbContext> factory)
    {
        using var db = factory.CreateDbContext();
        return BuiltInProfiles.EnsureSeeded(db);
    }
}

using FileCheck.Core.Data;
using FileCheck.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FileCheck.Core.Validation;

/// <summary>
/// Проверка файла с сохранением результата в БД (история проверок и замечаний).
/// Публичная точка входа для CheckControl: можно вызывать напрямую, без WPF-интерфейса.
/// </summary>
public sealed class ValidationService
{
    private readonly IDbContextFactory<FileCheckDbContext> _factory;

    public ValidationService(IDbContextFactory<FileCheckDbContext> factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    /// <summary>Проверка в фоновом потоке.</summary>
    public Task<ValidationResult> CheckFileAsync(string path, int profileId, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => CheckFile(path, profileId, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Проверяет файл по профилю из БД и сохраняет проверку с замечаниями.
    /// Ошибки доступа к файлу и несовпадение формата возвращаются как <see cref="ValidationResult.Completed"/> = false.
    /// </summary>
    public ValidationResult CheckFile(string path, int profileId, CancellationToken cancellationToken = default)
    {
        var fileName = string.IsNullOrWhiteSpace(path) ? string.Empty : Path.GetFileName(path);

        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return ValidationResult.Failed(fileName, "Файл не найден.");
            }

            ValidationProfile? profile;
            using (var db = _factory.CreateDbContext())
            {
                profile = db.Profiles
                    .AsNoTracking()
                    .Include(p => p.Rules)
                    .FirstOrDefault(p => p.Id == profileId);
            }

            if (profile is null)
            {
                return ValidationResult.Failed(fileName, $"Профиль проверки №{profileId} не найден.");
            }

            profile.Rules = profile.Rules.OrderBy(r => r.SortOrder).ThenBy(r => r.Id).ToList();
            cancellationToken.ThrowIfCancellationRequested();

            var run = FileValidator.Validate(path, profile);
            cancellationToken.ThrowIfCancellationRequested();

            using (var db = _factory.CreateDbContext())
            {
                db.Runs.Add(run);
                db.SaveChanges();
            }

            var message = run.Status switch
            {
                RunStatus.Passed =>
                    $"Проверка пройдена: записей {run.TotalRecords}, замечаний нет.",
                RunStatus.PassedWithWarnings =>
                    $"Проверка пройдена с замечаниями: предупреждений {run.WarningsCount}, записей {run.TotalRecords}.",
                _ => !run.StructureValid
                    ? $"Проверка не пройдена: структура файла нарушена, ошибок {run.ErrorsCount}."
                    : $"Проверка не пройдена: ошибок {run.ErrorsCount}, предупреждений {run.WarningsCount}, записей {run.TotalRecords}."
            };

            return new ValidationResult
            {
                Completed = true,
                RunId = run.Id,
                FileName = run.FileName,
                FilePath = run.FilePath,
                Status = run.Status,
                TotalRecords = run.TotalRecords,
                ValidRecords = run.ValidRecords,
                WarningRecords = run.WarningRecords,
                ErrorRecords = run.ErrorRecords,
                ErrorsCount = run.ErrorsCount,
                WarningsCount = run.WarningsCount,
                Message = message
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ValidationResult.Failed(fileName, ex.Message);
        }
    }

    /// <summary>Удаляет проверку вместе с её замечаниями.</summary>
    public bool DeleteRun(int runId)
    {
        using var db = _factory.CreateDbContext();
        var run = db.Runs.FirstOrDefault(r => r.Id == runId);
        if (run is null)
        {
            return false;
        }

        db.Runs.Remove(run);
        db.SaveChanges();
        return true;
    }

    /// <summary>Очищает историю проверок (замечания удаляются каскадно). Возвращает число удалённых проверок.</summary>
    public int ClearRuns()
    {
        using var db = _factory.CreateDbContext();
        var runs = db.Runs.ToList();
        if (runs.Count == 0)
        {
            return 0;
        }

        db.Runs.RemoveRange(runs);
        db.SaveChanges();
        return runs.Count;
    }
}

using FileCheck.Core.Models;

namespace FileCheck.App.Services;

/// <summary>
/// Диалоги, отвязанные от ViewModel (легко подменить в тестах и при интеграции в CheckControl).
/// </summary>
public interface IDialogService
{
    /// <summary>Диалог выбора файлов; возвращает пустой массив при отмене.</summary>
    string[] OpenFiles(string title, string filter, string? initialDirectory);

    void ShowInfo(string title, string message);

    void ShowError(string title, string message);

    bool Confirm(string title, string message);

    /// <summary>
    /// Диалог создания/редактирования правила проверки. Возвращает изменённую копию правила
    /// или <c>null</c> при отмене.
    /// </summary>
    ValidationRule? EditRule(ValidationRule rule, bool isNew);
}

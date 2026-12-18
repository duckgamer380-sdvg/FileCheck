using FileCheck.App.Infrastructure;
using FileCheck.Core.Models;

namespace FileCheck.App.ViewModels;

/// <summary>
/// Строка таблицы правил профиля: обёртка над <see cref="ValidationRule"/>,
/// позволяющая быстро переключать флажки «включено» и «обязательное»
/// с немедленным сохранением в БД.
/// </summary>
public sealed class RuleItemViewModel : ObservableObject
{
    private readonly Action<RuleItemViewModel> _onFlagsChanged;
    private bool _isRequired;
    private bool _isEnabled;

    public RuleItemViewModel(ValidationRule rule, Action<RuleItemViewModel> onFlagsChanged)
    {
        Rule = rule;
        _onFlagsChanged = onFlagsChanged;
        _isRequired = rule.IsRequired;
        _isEnabled = rule.IsEnabled;
    }

    /// <summary>Исходная модель правила (используется при редактировании).</summary>
    public ValidationRule Rule { get; }

    public int RuleId => Rule.Id;

    public string FieldName => Rule.FieldName;

    public string Title => Rule.Title;

    public string DataTypeText => Rule.DataTypeText;

    public string AliasesText => Rule.AliasesText;

    public string ConstraintsText => Rule.ConstraintsText;

    public string CommentText => string.IsNullOrWhiteSpace(Rule.Comment) ? "—" : Rule.Comment;

    public bool IsRequired
    {
        get => _isRequired;
        set
        {
            if (!Set(ref _isRequired, value))
            {
                return;
            }

            _onFlagsChanged(this);
            OnPropertyChanged(nameof(ConstraintsText));
        }
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (!Set(ref _isEnabled, value))
            {
                return;
            }

            _onFlagsChanged(this);
            OnPropertyChanged(nameof(ConstraintsText));
        }
    }
}

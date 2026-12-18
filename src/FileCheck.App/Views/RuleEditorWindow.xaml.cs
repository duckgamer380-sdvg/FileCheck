using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FileCheck.Core.Models;
using FileCheck.Core.Profiles;
using ValidationRule = FileCheck.Core.Models.ValidationRule;

namespace FileCheck.App.Views;

/// <summary>
/// Модальное окно создания/изменения правила проверки. Вызывается через
/// <see cref="Services.IDialogService.EditRule"/>; проверка и нормализация
/// выполняются тем же <see cref="ProfileService.NormalizeDraft"/>, что и на сервере.
/// </summary>
public partial class RuleEditorWindow : Window
{
    private sealed record DataTypeOption(FieldDataType Value, string Title, string Hint);

    private static readonly DataTypeOption[] DataTypes =
    {
        new(FieldDataType.String, "Строка", "Произвольный текст: проверяются обязательность, длина и шаблон."),
        new(FieldDataType.Integer, "Целое число", "Цифры без разделителей: проверяются диапазон и шаблон."),
        new(FieldDataType.Decimal, "Число (decimal)", "Суммы в форматах 1234.56, 1 234,56 и т. п.: проверяются диапазон и шаблон."),
        new(FieldDataType.Date, "Дата / дата-время", "Форматы dd.MM.yyyy[ HH:mm[:ss]], yyyy-MM-dd[T HH:mm[:ss]] и близкие варианты."),
        new(FieldDataType.Inn, "ИНН (10 или 12 цифр)", "Ровно 10 или 12 цифр."),
        new(FieldDataType.Fpd, "ФПД (10 цифр)", "Ровно 10 цифр."),
        new(FieldDataType.Fn, "ФН (10–16 цифр)", "От 10 до 16 цифр."),
        new(FieldDataType.Kkt, "Рег. № ККТ (14–16 цифр)", "От 14 до 16 цифр.")
    };

    private readonly ValidationRule _rule;

    public RuleEditorWindow(ValidationRule rule, bool isNew)
    {
        ArgumentNullException.ThrowIfNull(rule);
        InitializeComponent();

        _rule = rule.Clone();
        _rule.Id = rule.Id;
        _rule.ProfileId = rule.ProfileId;

        Title = isNew ? "Новое правило проверки" : "Изменение правила проверки";
        HeadingText.Text = Title;
        SubtitleText.Text = isNew
            ? "Опишите поле файла, его обязательность и допустимый формат значения. Правило будет добавлено в конец списка."
            : "Изменения вступят в силу для следующих проверок этого профиля.";

        DataTypeBox.ItemsSource = DataTypes;
        DataTypeBox.DisplayMemberPath = nameof(DataTypeOption.Title);
        DataTypeBox.SelectedItem = DataTypes.FirstOrDefault(d => d.Value == _rule.DataType) ?? DataTypes[0];

        FieldNameBox.Text = _rule.FieldName;
        TitleBox.Text = _rule.Title;
        AliasesBox.Text = _rule.Aliases ?? string.Empty;
        RequiredBox.IsChecked = _rule.IsRequired;
        EnabledBox.IsChecked = _rule.IsEnabled;
        MinLengthBox.Text = _rule.MinLength?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        MaxLengthBox.Text = _rule.MaxLength?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        MinValueBox.Text = FormatDecimal(_rule.MinValue);
        MaxValueBox.Text = FormatDecimal(_rule.MaxValue);
        PatternBox.Text = _rule.Pattern ?? string.Empty;
        CommentBox.Text = _rule.Comment ?? string.Empty;

        UpdateDataTypeHint();
        Loaded += (_, _) => FieldNameBox.Focus();
    }

    /// <summary>Нормализованное правило после нажатия «Сохранить»; null при отмене.</summary>
    public ValidationRule? Result { get; private set; }

    private void DataTypeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateDataTypeHint();
    }

    private void UpdateDataTypeHint()
    {
        if (DataTypeHintText is null)
        {
            return;
        }

        DataTypeHintText.Text = DataTypeBox.SelectedItem is DataTypeOption option ? option.Hint : string.Empty;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var draft = _rule.Clone();
        draft.FieldName = FieldNameBox.Text;
        draft.Title = TitleBox.Text;
        draft.Aliases = AliasesBox.Text;
        draft.DataType = DataTypeBox.SelectedItem is DataTypeOption option ? option.Value : FieldDataType.String;
        draft.IsRequired = RequiredBox.IsChecked == true;
        draft.IsEnabled = EnabledBox.IsChecked == true;

        var minLength = ParseOptionalInt(MinLengthBox.Text, "Минимальная длина", out var error);
        if (error is not null)
        {
            ShowError(error);
            MinLengthBox.Focus();
            return;
        }

        draft.MinLength = minLength;

        var maxLength = ParseOptionalInt(MaxLengthBox.Text, "Максимальная длина", out error);
        if (error is not null)
        {
            ShowError(error);
            MaxLengthBox.Focus();
            return;
        }

        draft.MaxLength = maxLength;

        var minValue = ParseOptionalDecimal(MinValueBox.Text, "Минимальное значение", out error);
        if (error is not null)
        {
            ShowError(error);
            MinValueBox.Focus();
            return;
        }

        draft.MinValue = minValue;

        var maxValue = ParseOptionalDecimal(MaxValueBox.Text, "Максимальное значение", out error);
        if (error is not null)
        {
            ShowError(error);
            MaxValueBox.Focus();
            return;
        }

        draft.MaxValue = maxValue;
        draft.Pattern = PatternBox.Text;
        draft.Comment = CommentBox.Text;

        try
        {
            Result = ProfileService.NormalizeDraft(draft);
            HideError();
            DialogResult = true;
        }
        catch (ArgumentException ex)
        {
            ShowError(ex.Message);
            FieldNameBox.Focus();
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorPanel.Visibility = Visibility.Visible;
    }

    private void HideError()
    {
        ErrorText.Text = string.Empty;
        ErrorPanel.Visibility = Visibility.Collapsed;
    }

    private static int? ParseOptionalInt(string? text, string title, out string? error)
    {
        error = null;
        var value = (text ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            return null;
        }

        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result < 0)
        {
            error = $"{title}: укажите целое неотрицательное число или оставьте поле пустым.";
            return null;
        }

        return result;
    }

    private static decimal? ParseOptionalDecimal(string? text, string title, out string? error)
    {
        error = null;
        var value = (text ?? string.Empty)
            .Trim()
            .Replace(" ", string.Empty)
            .Replace("\u00A0", string.Empty);

        if (value.Length == 0)
        {
            return null;
        }

        value = value.Replace(',', '.');
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            error = $"{title}: укажите число (например, 0,01) или оставьте поле пустым.";
            return null;
        }

        return result;
    }

    private static string FormatDecimal(decimal? value)
    {
        return value is decimal number
            ? number.ToString("0.############################", CultureInfo.InvariantCulture)
            : string.Empty;
    }
}

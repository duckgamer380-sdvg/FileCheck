using FileCheck.Core.Models;

namespace FileCheck.App.ViewModels;

/// <summary>Элемент выпадающего списка фильтра по важности замечаний.</summary>
public sealed class IssueSeverityFilterOption
{
    public IssueSeverityFilterOption(IssueSeverity? severity, string title)
    {
        Severity = severity;
        Title = title;
    }

    public IssueSeverity? Severity { get; }

    public string Title { get; }

    public override string ToString() => Title;
}

/// <summary>Элемент выпадающего списка фильтра по области замечаний.</summary>
public sealed class IssueScopeFilterOption
{
    public IssueScopeFilterOption(IssueScope? scope, string title)
    {
        Scope = scope;
        Title = title;
    }

    public IssueScope? Scope { get; }

    public string Title { get; }

    public override string ToString() => Title;
}

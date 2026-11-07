using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.Core.Localization;

namespace AvaloniaAgentWorkspace.App;

/// <summary>
/// Given a view model, returns the corresponding view if possible.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
        {
            return null;
        }

        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type != null)
        {
            return (Control)Activator.CreateInstance(type)!;
        }

        // Localized fallback: design mode has no locator, so the type name is shown instead.
        var localization = LocalizationLocator.Current;

        return new TextBlock
        {
            Text = localization is null ? name : localization.Get("Errors.ViewNotFound", name),
            TextWrapping = TextWrapping.Wrap,
        };
    }

    public bool Match(object? data)
    {
        return data is ViewModelBase;
    }
}

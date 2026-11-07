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

        var type = ResolveViewType(param.GetType());

        if (type != null)
        {
            return (Control)Activator.CreateInstance(type)!;
        }

        // Localized fallback: design mode has no locator, so the type name is shown instead.
        var localization = LocalizationLocator.Current;
        var name = ViewNameOf(param.GetType()) ?? param.GetType().Name;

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

    /// <summary>
    /// Resolves the view type that belongs to a view model type by replacing
    /// <c>ViewModel</c> with <c>View</c> in the full type name.
    /// </summary>
    /// <remarks>
    /// The lookup starts in the assembly of the view model, so views a plugin ships next to its
    /// view models resolve as well; <see cref="Type.GetType(string)"/> only sees assemblies that
    /// are already loaded into the default context.
    /// </remarks>
    /// <param name="viewModelType">View model type to resolve.</param>
    /// <returns>The view type, or <see langword="null"/> when no view matches.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="viewModelType"/> is <see langword="null"/>.</exception>
    internal static Type? ResolveViewType(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        var name = ViewNameOf(viewModelType);

        if (name is null)
        {
            return null;
        }

        return viewModelType.Assembly.GetType(name, throwOnError: false)
            ?? Type.GetType(name, throwOnError: false);
    }

    private static string? ViewNameOf(Type viewModelType) =>
        viewModelType.FullName?.Replace("ViewModel", "View", StringComparison.Ordinal);
}

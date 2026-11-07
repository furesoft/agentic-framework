using System;
using Avalonia.Controls;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;
using PleasantUI;

namespace AvaloniaAgentWorkspace.App;

/// <summary>
/// Creates the view a plugin page contributes, together with its view model.
/// </summary>
/// <remarks>
/// Plugin view models cannot derive from the view model base of the application, so the shell
/// cannot hand them to the <see cref="ViewLocator"/>. The factory resolves the view by name inside
/// the plugin assembly instead and binds the view model itself.
/// </remarks>
internal static class PluginViewFactory
{
    /// <summary>Creates the view of a page.</summary>
    /// <param name="page">Page the plugin contributed.</param>
    /// <returns>The view with its data context set, or <see langword="null"/> when the page cannot be created.</returns>
    public static Control? TryCreate(PluginPage page)
    {
        ArgumentNullException.ThrowIfNull(page);

        try
        {
            var viewModel = page.CreateViewModel();
            var viewType = ViewLocator.ResolveViewType(viewModel.GetType());

            if (viewType is null || Activator.CreateInstance(viewType) is not Control view)
            {
                return null;
            }

            view.DataContext = viewModel;

            return view;
        }
        catch (Exception)
        {
            // Plugin assemblies are third-party code: a broken page must not take the shell down,
            // so the navigation simply stays without that entry.
            return null;
        }
    }
}

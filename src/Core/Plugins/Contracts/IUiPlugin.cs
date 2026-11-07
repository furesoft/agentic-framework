using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Plugin that contributes pages to the application UI.
/// </summary>
/// <remarks>
/// A contribution references a view model type only; the view is resolved by the application's
/// view locator. That keeps the contract free of Avalonia types.
/// </remarks>
public interface IUiPlugin : IAgentWorkspacePlugin
{
    /// <summary>Pages the plugin adds to the navigation.</summary>
    IReadOnlyList<PluginViewContribution> Views { get; }
}

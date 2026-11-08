using System;
using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One collapsible group of the tool catalog: all functions that belong to the same plugin.
/// </summary>
/// <remarks>
/// The groups start collapsed so the page stays readable as soon as several plugins are loaded. The
/// heading carries the number of tools, so a closed group still tells what hides inside.
/// </remarks>
public sealed partial class ToolApprovalGroupViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;

    /// <summary>Creates the group for one plugin.</summary>
    /// <param name="pluginName">Name of the plugin whose functions the group holds.</param>
    /// <param name="localization">Source of the localized tool count.</param>
    public ToolApprovalGroupViewModel(string pluginName, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(pluginName);
        ArgumentNullException.ThrowIfNull(localization);

        PluginName = pluginName;
        _localization = localization;
    }

    /// <summary>Gets the name of the plugin whose functions the group holds.</summary>
    public string PluginName { get; }

    /// <summary>Gets the tool rows of the group.</summary>
    public ObservableCollection<ToolApprovalItemViewModel> Tools { get; } = [];

    /// <summary>Gets or sets a value indicating whether the group is currently open.</summary>
    [ObservableProperty]
    private bool _isExpanded;

    /// <summary>Gets the localized number of tools shown next to the plugin name.</summary>
    public string Summary => string.Format(_localization["Settings.Tools.GroupCount"], Tools.Count);

    /// <summary>Re-reads the localized count after a language switch.</summary>
    public void RefreshLocalization() => OnPropertyChanged(nameof(Summary));
}

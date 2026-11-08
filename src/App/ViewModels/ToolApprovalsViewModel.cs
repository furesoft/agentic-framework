using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Settings page for the tool approvals: lists every registered function, switches the permanent
/// grant of a single tool and shows the resulting list of permanently allowed tools.
/// </summary>
/// <remarks>
/// The page has a navigation entry of its own because the catalog grows with every plugin and would
/// push the general settings apart. Read-only tools are shown checked and disabled: they never ask
/// for approval, so a switch would promise nothing.
/// </remarks>
public sealed partial class ToolApprovalsViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IToolApprovalService _approvals;
    private readonly ISemanticKernelService _kernel;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    /// <summary>The resource key of the currently shown complaint; <c>null</c> when there is none.</summary>
    private string? _globalApprovalStatusKey;

    /// <summary>Initializes a new instance of the <see cref="ToolApprovalsViewModel"/> class.</summary>
    /// <param name="localization">Source of every visible text.</param>
    /// <param name="approvals">Owns the permanent grants.</param>
    /// <param name="kernel">Provides the registered functions.</param>
    public ToolApprovalsViewModel(
        ILocalizationService localization,
        IToolApprovalService approvals,
        ISemanticKernelService kernel)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(approvals);
        ArgumentNullException.ThrowIfNull(kernel);

        _localization = localization;
        _approvals = approvals;
        _kernel = kernel;

        RefreshGlobalApprovals();
        RefreshRegisteredTools();

        // The localization service keeps culture handlers as weak references, so the delegate needs
        // a strong root here to stay subscribed.
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;
    }

    /// <summary>
    /// Gets the registered functions grouped by plugin. Each group is collapsed by default and each
    /// row switches the permanent approval of that single tool, so the user never has to type a
    /// function name.
    /// </summary>
    public ObservableCollection<ToolApprovalGroupViewModel> ToolGroups { get; } = [];

    /// <summary>
    /// Gets the tools the user allowed permanently. They run without asking in every session and at
    /// every approval level; the list is the only way to withdraw such a grant again.
    /// </summary>
    public ObservableCollection<string> GlobalToolApprovals { get; } = [];

    /// <summary>The function name the user is adding to the permanently allowed tools.</summary>
    [ObservableProperty]
    private string _newGlobalToolApproval = string.Empty;

    /// <summary>Complains about an unusable function name; cleared on the next successful add.</summary>
    [ObservableProperty]
    private string? _globalApprovalStatus;

    /// <summary>Heading of the page.</summary>
    public string Title => _localization["Settings.Tools.Title"];

    /// <summary>Explains what the page is for.</summary>
    public string Description => _localization["Settings.Tools.Description"];

    /// <summary>Heading of the registered tool catalog.</summary>
    public string ToolsLabel => _localization["Settings.Tools.Label"];

    /// <summary>Explains what the switches of the catalog do.</summary>
    public string ToolsHint => _localization["Settings.Tools.Hint"];

    /// <summary>Shown instead of the catalog while no tool is registered.</summary>
    public string ToolsEmpty => _localization["Settings.Tools.Empty"];

    /// <summary>Label of the button that re-reads the kernel registrations.</summary>
    public string ToolsRefreshLabel => _localization["Settings.Tools.Refresh"];

    /// <summary>Heading of the section with the permanently allowed tools.</summary>
    public string ToolApprovalsLabel => _localization["Settings.ToolApprovals.Label"];

    /// <summary>Explains what a permanent grant means and how it is withdrawn.</summary>
    public string ToolApprovalsHint => _localization["Settings.ToolApprovals.Hint"];

    /// <summary>Shown instead of the list while nothing was allowed permanently.</summary>
    public string ToolApprovalsEmpty => _localization["Settings.ToolApprovals.Empty"];

    /// <summary>Label of the button next to a grant.</summary>
    public string ToolApprovalsRevokeLabel => _localization["Settings.ToolApprovals.Revoke"];

    /// <summary>Label of the button that adds a function name by hand.</summary>
    public string ToolApprovalsAddLabel => _localization["Settings.ToolApprovals.Add"];

    /// <summary>Example text shown while the name field is empty.</summary>
    public string ToolApprovalsPlaceholder => _localization["Settings.ToolApprovals.Placeholder"];

    /// <summary>Gets a value indicating whether the catalog has entries.</summary>
    public bool HasRegisteredTools => ToolGroups.Count > 0;

    /// <summary>Gets a value indicating whether the list has entries.</summary>
    public bool HasGlobalToolApprovals => GlobalToolApprovals.Count > 0;

    /// <summary>Gets a value indicating whether a complaint is shown.</summary>
    public bool HasGlobalApprovalStatus => _globalApprovalStatusKey is not null;

    /// <summary>Re-reads the kernel registrations, for example after a plugin was loaded.</summary>
    [RelayCommand]
    private void RefreshTools() => RefreshRegisteredTools();

    /// <summary>Adds the typed function name to the permanently allowed tools.</summary>
    [RelayCommand]
    private void AddGlobalApproval()
    {
        var name = NewGlobalToolApproval?.Trim() ?? string.Empty;

        // Only the plugin-qualified form is useful: the approval matches the exact function name,
        // so a bare "screenshot" would never be honoured.
        if (name.Length == 0 || !name.Contains('.', StringComparison.Ordinal))
        {
            SetGlobalApprovalStatus("Settings.ToolApprovals.Invalid");
            return;
        }

        _approvals.GrantGlobally(name);
        NewGlobalToolApproval = string.Empty;
        ClearGlobalApprovalStatus();
        RefreshGlobalApprovals();
        RefreshRegisteredTools();
    }

    /// <summary>Withdraws a permanent grant, so the tool asks again.</summary>
    /// <param name="functionName">The function to remove.</param>
    [RelayCommand]
    private void RevokeGlobalApproval(string? functionName)
    {
        if (string.IsNullOrWhiteSpace(functionName))
        {
            return;
        }

        _approvals.RevokeGlobal(functionName);
        ClearGlobalApprovalStatus();
        RefreshGlobalApprovals();
        RefreshRegisteredTools();
    }

    private void ClearGlobalApprovalStatus()
    {
        _globalApprovalStatusKey = null;
        GlobalApprovalStatus = null;
        OnPropertyChanged(nameof(HasGlobalApprovalStatus));
    }

    private void SetGlobalApprovalStatus(string key)
    {
        _globalApprovalStatusKey = key;
        GlobalApprovalStatus = _localization[key];
        OnPropertyChanged(nameof(HasGlobalApprovalStatus));
    }

    private void RefreshGlobalApprovals()
    {
        GlobalToolApprovals.Clear();

        foreach (var name in _approvals.GetGlobalGrants())
        {
            GlobalToolApprovals.Add(name);
        }

        OnPropertyChanged(nameof(HasGlobalToolApprovals));
    }

    private void RefreshRegisteredTools()
    {
        // Rebuilding the list must not collapse the groups the user just opened.
        var expandedPlugins = ToolGroups
            .Where(group => group.IsExpanded)
            .Select(group => group.PluginName)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var group in ToolGroups)
        {
            foreach (var item in group.Tools)
            {
                item.PropertyChanged -= OnToolItemChanged;
            }
        }

        ToolGroups.Clear();

        // Kernel registrations arrive plugin by plugin, so keeping the order of the first
        // appearance keeps the built-in plugins on top.
        foreach (var entry in _kernel.RegisteredTools)
        {
            var group = ToolGroups.FirstOrDefault(candidate => candidate.PluginName == entry.PluginName);

            if (group is null)
            {
                group = new ToolApprovalGroupViewModel(entry.PluginName, _localization)
                {
                    IsExpanded = expandedPlugins.Contains(entry.PluginName),
                };

                ToolGroups.Add(group);
            }

            var item = new ToolApprovalItemViewModel(entry, _approvals, _localization);
            item.PropertyChanged += OnToolItemChanged;
            group.Tools.Add(item);
        }

        OnPropertyChanged(nameof(HasRegisteredTools));
    }

    /// <summary>
    /// Keeps the list of permanent grants in sync when a switch of the catalog is flipped, so both
    /// views of the same state never disagree.
    /// </summary>
    private void OnToolItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ToolApprovalItemViewModel.IsAllowed))
        {
            return;
        }

        ClearGlobalApprovalStatus();
        RefreshGlobalApprovals();
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ToolsLabel));
        OnPropertyChanged(nameof(ToolsHint));
        OnPropertyChanged(nameof(ToolsEmpty));
        OnPropertyChanged(nameof(ToolsRefreshLabel));
        OnPropertyChanged(nameof(ToolApprovalsLabel));
        OnPropertyChanged(nameof(ToolApprovalsHint));
        OnPropertyChanged(nameof(ToolApprovalsEmpty));
        OnPropertyChanged(nameof(ToolApprovalsRevokeLabel));
        OnPropertyChanged(nameof(ToolApprovalsAddLabel));
        OnPropertyChanged(nameof(ToolApprovalsPlaceholder));

        // The status line keeps its key, so it follows the language switch as well.
        if (_globalApprovalStatusKey is not null)
        {
            GlobalApprovalStatus = _localization[_globalApprovalStatusKey];
        }

        // The rows and groups carry their own texts, so they are rebuilt with the new language.
        RefreshRegisteredTools();
    }
}

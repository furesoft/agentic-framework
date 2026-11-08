using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One row of the tool catalog in the settings: shows a registered function and switches its
/// permanent approval on and off.
/// </summary>
public sealed partial class ToolApprovalItemViewModel : ObservableObject
{
    private readonly IToolApprovalService _approvals;
    private readonly ILocalizationService _localization;

    /// <summary>Set while the constructor copies the stored grant into the switch, so building the
    /// list does not write grants back into the settings file.</summary>
    private bool _isInitializing;

    /// <summary>Backing field of <see cref="IsAllowed"/>.</summary>
    private bool _isAllowed;

    /// <summary>Creates the row for one registered function.</summary>
    /// <param name="entry">The function as it is registered with the kernel.</param>
    /// <param name="approvals">Service that stores the permanent grants.</param>
    /// <param name="localization">Source of the read-only badge text.</param>
    public ToolApprovalItemViewModel(
        ToolCatalogEntry entry,
        IToolApprovalService approvals,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(approvals);
        ArgumentNullException.ThrowIfNull(localization);

        _approvals = approvals;
        _localization = localization;
        FunctionName = entry.FunctionName;
        PluginName = entry.PluginName;
        Description = entry.Description;
        IsReadOnly = entry.IsReadOnly;

        _isInitializing = true;
        IsAllowed = IsReadOnly || _approvals.IsGrantedGlobally(FunctionName);
        _isInitializing = false;
    }

    /// <summary>Gets the plugin-qualified function name, for example <c>Window.screenshot</c>.</summary>
    public string FunctionName { get; }

    /// <summary>Gets the name of the owning plugin.</summary>
    public string PluginName { get; }

    /// <summary>Gets the description the model reads.</summary>
    public string Description { get; }

    /// <summary>Gets a value indicating whether a description exists at all.</summary>
    public bool HasDescription => Description.Length > 0;

    /// <summary>
    /// Gets a value indicating whether the tool only reads. Such a tool runs without asking, so the
    /// row is shown as allowed and cannot be switched off.
    /// </summary>
    public bool IsReadOnly { get; }

    /// <summary>Gets a value indicating whether the switch can be used at all.</summary>
    public bool IsEditable => !IsReadOnly;

    /// <summary>Gets the badge text that explains why the switch is disabled.</summary>
    public string ReadOnlyLabel => _localization["Settings.Tools.ReadOnly"];

    /// <summary>
    /// Gets or sets a value indicating whether the tool may run without asking. Switching the value
    /// grants or withdraws the permanent approval immediately.
    /// </summary>
    public bool IsAllowed
    {
        get => _isAllowed;
        set
        {
            if (!SetProperty(ref _isAllowed, value) || _isInitializing || IsReadOnly)
            {
                return;
            }

            if (value)
            {
                _approvals.GrantGlobally(FunctionName);
            }
            else
            {
                _approvals.RevokeGlobal(FunctionName);
            }
        }
    }
}

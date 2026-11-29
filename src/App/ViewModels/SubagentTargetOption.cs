using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One selectable delegation target in the agent editor. The option owns its own checked state so
/// the item template can bind to it without walking up to the page view model.
/// </summary>
public sealed partial class SubagentTargetOption : ObservableObject
{
    private readonly Action<SubagentTargetOption, bool> _onToggled;
    private bool _isSelected;

    /// <summary>Creates a target row.</summary>
    /// <param name="agentId">Identifier of the candidate agent.</param>
    /// <param name="name">Display name of the candidate agent.</param>
    /// <param name="isSelected">Whether the delegation is already granted.</param>
    /// <param name="onToggled">Callback invoked when the user changes the selection.</param>
    public SubagentTargetOption(
        string agentId,
        string name,
        bool isSelected,
        Action<SubagentTargetOption, bool> onToggled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);
        ArgumentNullException.ThrowIfNull(onToggled);

        AgentId = agentId;
        Name = name;
        _isSelected = isSelected;
        _onToggled = onToggled;
    }

    /// <summary>Gets the identifier of the candidate agent.</summary>
    public string AgentId { get; }

    /// <summary>Gets the display name of the candidate agent.</summary>
    public string Name { get; }

    /// <summary>Gets or sets a value indicating whether delegation to this agent is granted.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (!SetProperty(ref _isSelected, value))
            {
                return;
            }

            _onToggled(this, value);
        }
    }
}
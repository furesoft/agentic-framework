using System;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One selectable agent in a workflow step. The list is rebuilt whenever the agent store changes, so
/// a deleted agent disappears from the picker instead of leaving a stale entry.
/// </summary>
/// <param name="Id">Identifier of the agent.</param>
/// <param name="Name">Display name of the agent.</param>
public sealed record AgentChoiceOption(string Id, string Name)
{
    /// <summary>Gets the caption shown in the combo box.</summary>
    public string Caption => string.IsNullOrWhiteSpace(Name) ? Id : Name;

    /// <inheritdoc />
    public override string ToString() => Caption;

    /// <summary>Creates an option from an agent configuration.</summary>
    /// <param name="agent">Configuration to project.</param>
    /// <returns>The option for the picker.</returns>
    public static AgentChoiceOption FromAgent(Core.Models.AgentConfig agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        return new AgentChoiceOption(agent.Id, agent.Name);
    }
}
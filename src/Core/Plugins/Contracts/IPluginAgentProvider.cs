using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Plugin that contributes agents to the workspace. The host lists them in the agent picker as
/// read-only entries and removes them again when the plugin is deactivated.
/// </summary>
/// <remarks>
/// A plugin agent may only use functions of its own plugin – the host discards any other name, so a
/// plugin cannot widen its permissions through an agent definition. Content is fetched on demand
/// (<see cref="PluginAgentContextStrategy.OnDemand"/>), never embedded into the system prompt.
/// The contract contains no UI, Semantic Kernel or host service types.
/// </remarks>
public interface IPluginAgentProvider : IAgentWorkspacePlugin
{
    /// <summary>
    /// Returns the agents the plugin currently offers. Called again whenever the agent catalog is
    /// refreshed, so the result must be stable for unchanged data.
    /// </summary>
    /// <param name="context">Language, optional search term and session identifier.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <returns>The contributed agents; an empty list means "nothing right now".</returns>
    Task<IReadOnlyList<PluginAgentDefinition>> GetAgentsAsync(
        PluginAgentContext context,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Raised when the set of agents changes without a host request, for example because the plugin
    /// fetched new data in the background.
    /// </summary>
    event EventHandler? AgentsChanged;
}
using System;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Decides which registered plugins an agent may use. Keeping the decision free of Semantic Kernel
/// types makes the gating testable without a kernel and keeps the rule in one place.
/// </summary>
public static class AgentFunctionSelector
{
    /// <summary>Tells whether a plugin is visible to the agent.</summary>
    /// <param name="pluginName">Name the plugin is registered under.</param>
    /// <param name="agent">
    /// Agent of the current request; <see langword="null"/> means "no agent", which keeps every
    /// plugin available so background work and tests behave as before.
    /// </param>
    /// <returns><see langword="true"/> when the agent may call the plugin's functions.</returns>
    public static bool IsPluginVisible(string pluginName, AgentConfig? agent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginName);

        if (agent is null)
        {
            return true;
        }

        // Delegation is opt-in: without a granted target the model must not even see the tools,
        // otherwise it tries to delegate and fails on every attempt.
        if (!SubagentLimits.AllowsDelegation(agent)
            && string.Equals(pluginName, SubAgentPlugin.PluginName, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return agent.EnabledPlugins.Count == 0
            || agent.EnabledPlugins.Contains(pluginName, StringComparer.OrdinalIgnoreCase);
    }
}
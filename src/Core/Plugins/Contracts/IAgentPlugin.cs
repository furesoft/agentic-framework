namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Plugin that contributes capabilities to the agent.
/// </summary>
public interface IAgentPlugin : IAgentWorkspacePlugin
{
    /// <summary>
    /// Instance whose public methods marked with <c>[KernelFunction]</c> are registered with the
    /// Semantic Kernel. Plugins whose functions live on the plugin itself return <c>this</c>.
    /// </summary>
    object AgentFunctions { get; }
}

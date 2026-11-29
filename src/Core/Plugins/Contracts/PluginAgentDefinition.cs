namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Describes one agent a plugin offers to the host. Instances are read-only descriptions; the host
/// materializes them as virtual, read-only entries in the agent picker.
/// </summary>
/// <param name="Id">Identifier that is unique inside the contributing plugin.</param>
/// <param name="Name">Display name, shown in the picker.</param>
/// <param name="Description">One-line description, used as a tooltip.</param>
/// <param name="SystemPrompt">Instruction the agent receives.</param>
/// <param name="FunctionNames">
/// Functions of the contributing plugin the agent may call; <see langword="null"/> means all of
/// them. Names outside the contributing plugin are discarded by the host.
/// </param>
/// <param name="IconKey">Optional icon name the host resolves, for example a Material icon.</param>
/// <param name="SortOrder">Order inside the plugin group; lower values come first.</param>
/// <param name="Tags">Optional labels for filtering.</param>
/// <param name="ContextStrategy">How the agent receives plugin data.</param>
public sealed record PluginAgentDefinition(
    string Id,
    string Name,
    string? Description,
    string SystemPrompt,
    IReadOnlyList<string>? FunctionNames = null,
    string? IconKey = null,
    int SortOrder = 0,
    IReadOnlyList<string>? Tags = null,
    PluginAgentContextStrategy ContextStrategy = PluginAgentContextStrategy.OnDemand);
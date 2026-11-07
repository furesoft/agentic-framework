namespace AvaloniaAgentWorkspace.Core.Agents;

/// <summary>
/// Describes one agent that ships with the application. Only localization keys are stored here,
/// never visible text: the catalog is language-neutral and the UI resolves the keys through
/// <c>ILocalizationService</c>. A built-in agent is never used directly – adding it creates an
/// ordinary, editable <c>AgentConfig</c> the user owns afterwards.
/// </summary>
/// <param name="Id">Stable identifier, used to recognise the definition and to look it up.</param>
/// <param name="NameKey">Localization key of the agent name.</param>
/// <param name="DescriptionKey">Localization key of the one-line description.</param>
/// <param name="PromptKey">Localization key of the system prompt.</param>
/// <param name="Temperature">Sampling temperature the created agent starts with.</param>
public sealed record BuiltInAgentDefinition(
    string Id,
    string NameKey,
    string DescriptionKey,
    string PromptKey,
    double Temperature = 0.7);

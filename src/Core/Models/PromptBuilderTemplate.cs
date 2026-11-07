namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Preset that pre-fills the CO-STAR fields of the prompt builder. Instances are built from
/// localized resources, so the values always match the active culture.
/// </summary>
public sealed class PromptBuilderTemplate
{
    /// <summary>Gets the stable identifier that keeps the selection across culture changes.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Gets the localized display name shown in the template selector.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the preset value of the context field.</summary>
    public string Context { get; init; } = string.Empty;

    /// <summary>Gets the preset value of the objective field.</summary>
    public string Objective { get; init; } = string.Empty;

    /// <summary>Gets the preset value of the style field.</summary>
    public string Style { get; init; } = string.Empty;

    /// <summary>Gets the preset value of the tone field.</summary>
    public string Tone { get; init; } = string.Empty;

    /// <summary>Gets the preset value of the audience field.</summary>
    public string Audience { get; init; } = string.Empty;

    /// <summary>Gets the preset value of the response format field.</summary>
    public string Response { get; init; } = string.Empty;
}

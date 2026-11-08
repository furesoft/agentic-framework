using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Describes the entries a reasoning effort selector offers and the localization key behind each
/// caption. It lives in Core so the chat row and the agent editor build the very same list and a
/// test can check the order without a UI or a resource file.
/// </summary>
/// <remarks>
/// The order is not arbitrary: the concrete levels are listed in their enum order, so the index of
/// a selector equals <c>(int)level</c> once the leading "default" entry is subtracted. That lets a
/// view bind <c>SelectedIndex</c> instead of holding option objects in the presentation model.
/// </remarks>
public static class ReasoningEffortOptions
{
    /// <summary>Caption of the chat entry that leaves the choice to the agent.</summary>
    public const string AgentDefaultCaptionKey = "Reasoning.Level.AgentDefault";

    /// <summary>Caption of the editor entry that leaves the choice to the provider.</summary>
    public const string ProviderDefaultCaptionKey = "Reasoning.Level.Default";

    /// <summary>Prefix of the caption keys of the concrete levels.</summary>
    public const string LevelCaptionKeyPrefix = "Reasoning.Level.";

    /// <summary>
    /// Gets the levels a conversation selector offers; <see langword="null"/> means "use the level
    /// of the agent", so the index of a concrete level equals <c>(int)level</c>.
    /// </summary>
    public static IReadOnlyList<ReasoningEffortLevel?> ForSession { get; } =
    [
        null,
        ReasoningEffortLevel.Off,
        ReasoningEffortLevel.Low,
        ReasoningEffortLevel.Medium,
        ReasoningEffortLevel.High,
    ];

    /// <summary>
    /// Gets the levels an agent editor offers, starting with <see cref="ReasoningEffortLevel.Default"/>;
    /// here the index equals <c>(int)level</c> as well.
    /// </summary>
    public static IReadOnlyList<ReasoningEffortLevel?> ForAgent { get; } =
    [
        ReasoningEffortLevel.Default,
        ReasoningEffortLevel.Off,
        ReasoningEffortLevel.Low,
        ReasoningEffortLevel.Medium,
        ReasoningEffortLevel.High,
    ];

    /// <summary>Gets the localized caption key of a selector entry.</summary>
    /// <param name="level">Level of the entry; <see langword="null"/> for the agent default entry.</param>
    /// <returns>The resource key of the caption.</returns>
    public static string CaptionKey(ReasoningEffortLevel? level) => level switch
    {
        null => AgentDefaultCaptionKey,
        ReasoningEffortLevel.Default => ProviderDefaultCaptionKey,
        _ => string.Concat(LevelCaptionKeyPrefix, ReasoningEffortPolicy.ToLocalizationSuffix(level.Value)),
    };

    /// <summary>
    /// Maps the selected index of a conversation selector back to the level it stands for.
    /// </summary>
    /// <param name="index">Index of the selected entry, or a negative value for "nothing selected".</param>
    /// <returns><see langword="null"/> for the agent default entry, else the level.</returns>
    public static ReasoningEffortLevel? SessionLevelAt(int index)
        => index >= 0 && index < ForSession.Count ? ForSession[index] : null;

    /// <summary>
    /// Maps the selected index of an agent editor selector back to the level it stands for.
    /// </summary>
    /// <param name="index">Index of the selected entry, or a negative value for "nothing selected".</param>
    /// <returns>The level, or <see cref="ReasoningEffortLevel.Default"/> when no entry is selected.</returns>
    public static ReasoningEffortLevel AgentLevelAt(int index)
        => index >= 0 && index < ForAgent.Count ? ForAgent[index] ?? ReasoningEffortLevel.Default : ReasoningEffortLevel.Default;

    /// <summary>Gets the index a conversation selector must show for a level.</summary>
    /// <param name="level">Override stored with the conversation; <see langword="null"/> for the agent default.</param>
    /// <returns>The index into <see cref="ForSession"/>.</returns>
    public static int SessionIndexOf(ReasoningEffortLevel? level)
        => level is null ? 0 : (int)level.Value;

    /// <summary>Gets the index an agent editor selector must show for a level.</summary>
    /// <param name="level">Level stored with the agent.</param>
    /// <returns>The index into <see cref="ForAgent"/>.</returns>
    public static int AgentIndexOf(ReasoningEffortLevel level) => (int)level;
}

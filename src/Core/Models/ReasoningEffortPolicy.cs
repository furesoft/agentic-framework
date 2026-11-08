using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Translates a <see cref="ReasoningEffortLevel"/> into the value a request carries and decides
/// whether the active provider understands that value at all. The reasoning effort is not part of
/// the OpenAI-compatible baseline: OpenRouter forwards it, LM Studio and Ollama control thinking in
/// their own model settings and ignore the field. Sending a value anyway would either be dropped
/// silently or rejected, so the request builder asks this class first.
/// </summary>
public static class ReasoningEffortPolicy
{
    /// <summary>
    /// Returns the wire value for a level, or <see langword="null"/> when nothing should be sent.
    /// <see cref="ReasoningEffortLevel.Off"/> deliberately maps to <see langword="null"/>: the
    /// OpenAI surface has no "none" member, so the only honest way to switch thinking off is to
    /// leave the field out and let the provider use its default.
    /// </summary>
    /// <param name="level">Level chosen by the user.</param>
    /// <returns><c>low</c>, <c>medium</c>, <c>high</c> or <see langword="null"/>.</returns>
    public static string? ToWireValue(ReasoningEffortLevel level) => level switch
    {
        ReasoningEffortLevel.Low => "low",
        ReasoningEffortLevel.Medium => "medium",
        ReasoningEffortLevel.High => "high",
        _ => null,
    };

    /// <summary>Gets a value indicating whether the level puts anything on the wire.</summary>
    /// <param name="level">Level chosen by the user.</param>
    /// <returns><see langword="true"/> for the three concrete levels.</returns>
    public static bool SendsValue(ReasoningEffortLevel level) => ToWireValue(level) is not null;

    /// <summary>
    /// Gets a value indicating whether the provider forwards <c>reasoning_effort</c>. An unknown
    /// OpenAI-compatible gateway is treated as supporting it - the field is optional there, so the
    /// cost of a false positive is an ignored parameter, not a failed request.
    /// </summary>
    /// <param name="kind">Provider the request goes to.</param>
    /// <returns><see langword="true"/> when the value may be sent.</returns>
    public static bool IsSupportedBy(ModelProviderKind kind) => kind switch
    {
        ModelProviderKind.OpenRouter => true,
        ModelProviderKind.OpenAiCompatible => true,
        ModelProviderKind.LmStudio => false,
        ModelProviderKind.Ollama => false,
        _ => false,
    };

    /// <summary>
    /// Gets a value indicating whether the combination of level and provider needs a warning:
    /// the user asked for a concrete effort but the provider would drop it.
    /// </summary>
    /// <param name="level">Level chosen by the user.</param>
    /// <param name="kind">Provider the request goes to.</param>
    /// <returns><see langword="true"/> when the UI and the run log should report the mismatch.</returns>
    public static bool IsUnsupported(ReasoningEffortLevel level, ModelProviderKind kind)
        => SendsValue(level) && !IsSupportedBy(kind);

    /// <summary>
    /// Resolves the value to put into the request: the mapped wire value when the provider supports
    /// it, otherwise <see langword="null"/>. The user's choice is never rewritten - it stays stored
    /// and becomes effective again as soon as a different provider is active.
    /// </summary>
    /// <param name="level">Level chosen by the user.</param>
    /// <param name="kind">Provider the request goes to.</param>
    /// <returns>The value for <c>reasoning_effort</c>, or <see langword="null"/>.</returns>
    public static string? ResolveWireValue(ReasoningEffortLevel level, ModelProviderKind kind)
        => IsSupportedBy(kind) ? ToWireValue(level) : null;

    /// <summary>
    /// Gets the localization key suffix used for a level, so the UI can label every entry of the
    /// selector without a second lookup table.
    /// </summary>
    /// <param name="level">Level to name.</param>
    /// <returns>The suffix below <c>Reasoning.Level.</c>.</returns>
    public static string ToLocalizationSuffix(ReasoningEffortLevel level) => level switch
    {
        ReasoningEffortLevel.Off => "Off",
        ReasoningEffortLevel.Low => "Low",
        ReasoningEffortLevel.Medium => "Medium",
        ReasoningEffortLevel.High => "High",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Default has no caption."),
    };

    /// <summary>Gets the levels the user can pick, in display order (without <see cref="ReasoningEffortLevel.Default"/>).</summary>
    public static IReadOnlyList<ReasoningEffortLevel> Selectable { get; } =
    [
        ReasoningEffortLevel.Off,
        ReasoningEffortLevel.Low,
        ReasoningEffortLevel.Medium,
        ReasoningEffortLevel.High,
    ];
}

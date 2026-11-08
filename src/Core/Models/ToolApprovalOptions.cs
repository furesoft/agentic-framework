using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// The three approval levels in display order, plus their localization keys.
/// </summary>
/// <remarks>
/// The order matches the numeric values of <see cref="ToolApprovalMode"/>, so a view can bind an
/// index and the language can be switched without the selection jumping - the same trick the
/// reasoning level uses.
/// </remarks>
public static class ToolApprovalOptions
{
    /// <summary>Localization key of the label in front of the selector.</summary>
    public const string LabelKey = "ToolApproval.Label";

    /// <summary>Prefix of the localized level captions.</summary>
    public const string CaptionKeyPrefix = "ToolApproval.";

    /// <summary>Gets the levels in display order.</summary>
    public static IReadOnlyList<ToolApprovalMode> All { get; } =
    [
        ToolApprovalMode.Autopilot,
        ToolApprovalMode.Manual,
        ToolApprovalMode.AllowForSession,
    ];

    /// <summary>Gets the localization key of a level's caption.</summary>
    /// <param name="mode">The level.</param>
    /// <returns>The key, e.g. <c>ToolApproval.Manual</c>.</returns>
    public static string CaptionKey(ToolApprovalMode mode) => CaptionKeyPrefix + mode;

    /// <summary>Gets the index a level is shown at.</summary>
    /// <param name="mode">The level.</param>
    /// <returns>The zero-based index, which equals the numeric value.</returns>
    public static int IndexOf(ToolApprovalMode mode) => (int)mode;

    /// <summary>Gets the level shown at an index, falling back to autopilot when the index is unknown.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The level at that position.</returns>
    public static ToolApprovalMode ModeAt(int index) =>
        index >= 0 && index < All.Count ? All[index] : ToolApprovalMode.Autopilot;
}

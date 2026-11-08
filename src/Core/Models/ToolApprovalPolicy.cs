using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Decides whether a tool call has to stop and ask the user.
/// </summary>
public static class ToolApprovalPolicy
{
    /// <summary>
    /// Answers whether the user must decide about a call.
    /// </summary>
    /// <param name="mode">The session's approval level.</param>
    /// <param name="alreadyGranted">
    /// Whether this function was already granted for the session, which only matters for
    /// <see cref="ToolApprovalMode.AllowForSession"/>.
    /// </param>
    /// <returns><see langword="true"/> when a dialog has to be shown.</returns>
    public static bool NeedsApproval(ToolApprovalMode mode, bool alreadyGranted) =>
        NeedsApproval(mode, alreadyGranted, globallyGranted: false);

    /// <summary>
    /// Answers whether the user must decide about a call.
    /// </summary>
    /// <param name="mode">The session's approval level.</param>
    /// <param name="alreadyGranted">
    /// Whether this function was already granted for the session, which only matters for
    /// <see cref="ToolApprovalMode.AllowForSession"/>.
    /// </param>
    /// <param name="globallyGranted">
    /// Whether the user allowed this function permanently. Such a grant is the user's own earlier
    /// decision, so it wins over every level - including <see cref="ToolApprovalMode.Manual"/>,
    /// which would otherwise ask again and make the permanent grant useless.
    /// </param>
    /// <returns><see langword="true"/> when a dialog has to be shown.</returns>
    public static bool NeedsApproval(
        ToolApprovalMode mode,
        bool alreadyGranted,
        bool globallyGranted) =>
        NeedsApproval(mode, alreadyGranted, globallyGranted, isReadOnly: false);

    /// <summary>
    /// Answers whether the user must decide about a call.
    /// </summary>
    /// <param name="mode">The session's approval level.</param>
    /// <param name="alreadyGranted">
    /// Whether this function was already granted for the session, which only matters for
    /// <see cref="ToolApprovalMode.AllowForSession"/>.
    /// </param>
    /// <param name="globallyGranted">Whether the user allowed this function permanently.</param>
    /// <param name="isReadOnly">
    /// Whether the tool only reads (see <see cref="ToolSafety"/>). A read-only tool cannot change
    /// anything, so it runs without a dialog in every level - the user only ever wanted to be asked
    /// about the calls that do something.
    /// </param>
    /// <returns><see langword="true"/> when a dialog has to be shown.</returns>
    public static bool NeedsApproval(
        ToolApprovalMode mode,
        bool alreadyGranted,
        bool globallyGranted,
        bool isReadOnly)
    {
        if (globallyGranted || isReadOnly)
        {
            return false;
        }

        return mode switch
        {
            // Autopilot never asks. Manual always asks, even for a function granted earlier - the
            // user chose to look at every single call.
            ToolApprovalMode.Autopilot => false,
            ToolApprovalMode.Manual => true,
            ToolApprovalMode.AllowForSession => !alreadyGranted,
            _ => false,
        };
    }
}

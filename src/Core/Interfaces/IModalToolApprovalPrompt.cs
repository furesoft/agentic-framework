using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Tool approval that is answered by a dialog on the desktop.
/// </summary>
/// <remarks>
/// The router needs to know whether a fallback prompt can actually show something. A Telegram run
/// happens while the window is minimised or closed, where opening a modal dialog would either block
/// the background run or steal the focus of the person sitting at the machine - the chat has to
/// answer instead. The marker interface keeps that distinction out of the router's logic.
/// </remarks>
public interface IModalToolApprovalPrompt : IToolApprovalPrompt
{
    /// <summary>Gets a value indicating whether a dialog can be shown right now.</summary>
    bool IsAvailable { get; }
}

using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Asks the host whether an unknown Telegram chat may talk to the bot.
/// </summary>
/// <remarks>
/// The bridge polls on a background thread, so an implementation has to marshal itself onto the UI
/// thread before it opens a dialog. When no implementation is registered the channel falls back to
/// telling the chat its own identifier instead of asking anybody.
/// </remarks>
public interface ITelegramChatApprovalPrompt
{
    /// <summary>Gets a value indicating whether a dialog can be shown right now.</summary>
    bool IsAvailable { get; }

    /// <summary>Shows the approval question for one unknown chat.</summary>
    /// <param name="request">The chat that asked for access.</param>
    /// <param name="cancellationToken">Token used to abort the question.</param>
    /// <returns><see langword="true"/> when the user approved the chat.</returns>
    Task<bool> AskAsync(TelegramChatApprovalRequest request, CancellationToken cancellationToken = default);
}

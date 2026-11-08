using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// A prompt that approves nothing. Used when the host cannot show a dialog: the channel then tells
/// the unknown chat its own identifier instead of granting access silently.
/// </summary>
public sealed class NullTelegramChatApprovalPrompt : ITelegramChatApprovalPrompt
{
    /// <summary>Initializes a new instance of the <see cref="NullTelegramChatApprovalPrompt"/> class.</summary>
    public NullTelegramChatApprovalPrompt()
    {
    }

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<bool> AskAsync(
        TelegramChatApprovalRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}

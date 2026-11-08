using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Answers a tool approval that arrives while a chat is waiting.
/// </summary>
/// <param name="request">The pending call.</param>
/// <param name="cancellationToken">Cancellation token.</param>
/// <returns>
/// The decision, or <see langword="null"/> when the chat did not answer in time. <see langword="null"/>
/// is not a yes: a Telegram message can wait forever, and running a call because nobody replied would
/// defeat the purpose of asking.
/// </returns>
public delegate Task<ToolApprovalChoice?> TelegramApprovalHandler(
    ToolApprovalRequest request,
    CancellationToken cancellationToken);

/// <summary>
/// Hands a pending tool approval to the Telegram chat that caused it.
/// </summary>
/// <remarks>
/// The tool filter lives in the core and has no idea who started the run; the prompt contract has no
/// parameter to say so either. An <see cref="AsyncLocal{T}"/> scoped handler closes that gap without
/// changing either signature: the channel sets it for the duration of one processed message, and the
/// prompt router picks it up on the same logical call path. The value flows into the model call and
/// every continuation it spawns, and disappears when the message is finished.
/// </remarks>
public static class TelegramApprovalChannel
{
    private static readonly AsyncLocal<TelegramApprovalHandler?> CurrentHandler = new();

    /// <summary>Gets the handler of the message currently being processed.</summary>
    public static TelegramApprovalHandler? Current => CurrentHandler.Value;

    /// <summary>Gets a value indicating whether the current call path belongs to a Telegram run.</summary>
    public static bool IsActive => CurrentHandler.Value is not null;

    /// <summary>Makes a handler current until the returned scope is disposed.</summary>
    /// <param name="handler">The handler of the message.</param>
    /// <returns>A scope that restores the previous handler.</returns>
    public static IDisposable Begin(TelegramApprovalHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var previous = CurrentHandler.Value;
        CurrentHandler.Value = handler;

        return new Scope(previous);
    }

    private sealed class Scope(TelegramApprovalHandler? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentHandler.Value = previous;
        }
    }
}

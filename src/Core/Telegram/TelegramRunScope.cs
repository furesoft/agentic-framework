namespace AvaloniaAgentWorkspace.Core.Telegram;

/// <summary>
/// Remembers which Telegram chat the current answer belongs to.
/// </summary>
/// <remarks>
/// The kernel function that lets an agent write into a chat lives in the same core as every other
/// tool, so it cannot ask anybody "who started this run?". An <see cref="AsyncLocal{T}"/> closes the
/// gap the same way <see cref="TelegramApprovalChannel"/> does for tool approvals: the bridge sets the
/// chat for the duration of one processed message, the value flows into the model call and every
/// continuation it spawns, and disappears when the message is finished. Outside a Telegram run the
/// value is <see langword="null"/>, which is what tells the kernel function that there is no chat.
/// </remarks>
public static class TelegramRunScope
{
    private static readonly AsyncLocal<long?> CurrentChatId = new();

    /// <summary>Gets the chat of the message currently being processed, or <see langword="null"/>.</summary>
    public static long? ChatId => CurrentChatId.Value;

    /// <summary>Gets a value indicating whether the current call path belongs to a Telegram run.</summary>
    public static bool IsActive => CurrentChatId.Value is not null;

    /// <summary>Makes a chat current until the returned scope is disposed.</summary>
    /// <param name="chatId">The chat that sent the message.</param>
    /// <returns>A scope that restores the previous chat.</returns>
    public static IDisposable Begin(long chatId)
    {
        var previous = CurrentChatId.Value;
        CurrentChatId.Value = chatId;

        return new Scope(previous);
    }

    private sealed class Scope(long? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentChatId.Value = previous;
        }
    }
}

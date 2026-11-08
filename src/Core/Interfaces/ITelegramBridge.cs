using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Creates a Bot API client for a token.
/// </summary>
/// <remarks>
/// The token is part of every Bot API URL, so a client cannot be reused after the token changed. The
/// factory owns the shared <see cref="HttpClient"/> and hands out a client per token; the bridge
/// rebuilds its client when the settings page stores a new token.
/// </remarks>
public interface ITelegramBotApiFactory
{
    /// <summary>Creates a client bound to a token.</summary>
    /// <param name="token">Bot token.</param>
    /// <returns>A client that must be disposed by the caller.</returns>
    ITelegramBotApi Create(string token);
}

/// <summary>
/// Current state of the Telegram channel, as shown on the settings page.
/// </summary>
public enum TelegramBridgeState
{
    /// <summary>The channel is not running.</summary>
    Stopped = 0,

    /// <summary>The channel is connecting and has not read the bot identity yet.</summary>
    Starting = 1,

    /// <summary>The channel is polling for updates.</summary>
    Running = 2,

    /// <summary>
    /// Another process is polling the same token. Telegram allows one <c>getUpdates</c> consumer, so
    /// a second instance must stay quiet instead of fighting for the updates.
    /// </summary>
    Conflict = 3,

    /// <summary>The channel stopped because of a failure; <see cref="ITelegramBridge.LastError"/> says why.</summary>
    Failed = 4,
}

/// <summary>
/// Runs the Telegram channel: polls updates, maps chats to sessions and forwards messages to an agent.
/// </summary>
/// <remarks>
/// The bridge is a transport, not an agent: it owns no conversation state and no prompt of its own.
/// It binds a chat to a <see cref="ChatSession"/>, sends the session history to the kernel and writes
/// the answer back into the same session, so a Telegram conversation is visible in the desktop UI and
/// can be continued there.
/// </remarks>
public interface ITelegramBridge
{
    /// <summary>Raised after <see cref="State"/> changed.</summary>
    event EventHandler<TelegramBridgeState>? StateChanged;

    /// <summary>Raised after a message was answered or rejected, so the page can update its counters.</summary>
    event EventHandler? ActivityChanged;

    /// <summary>Raised when a chat was approved through the desktop dialog, so the page can reload the list.</summary>
    event EventHandler? AllowedChatsChanged;

    /// <summary>Gets the current state.</summary>
    TelegramBridgeState State { get; }

    /// <summary>Gets the identity of the bot, once the connection succeeded.</summary>
    TelegramBotIdentity? Identity { get; }

    /// <summary>Gets the last error, for the status line on the settings page.</summary>
    string? LastError { get; }

    /// <summary>Gets the number of handled messages since the application started.</summary>
    long HandledMessages { get; }

    /// <summary>Starts polling if the settings allow it. Calling it twice does nothing.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>Stops polling. A message being processed still finishes.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>Restarts the channel when the settings changed; a disabled channel is stopped.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ApplySettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Checks a token without touching the running channel (<c>getMe</c>).</summary>
    /// <param name="token">Token to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The bot identity, or <see langword="null"/> when the token is not usable.</returns>
    Task<TelegramBotIdentity?> TestConnectionAsync(string token, CancellationToken cancellationToken = default);
}

namespace AvaloniaAgentWorkspace.Core.Telegram;

/// <summary>
/// Outcome of one Telegram Bot API call.
/// </summary>
/// <remarks>
/// The Bot API answers a bad request with HTTP 200 and <c>"ok": false</c> plus an error code, so a
/// call that fails for a business reason is a normal return value here and never an exception. Only
/// a broken transport (no network, DNS) still throws, and the caller decides whether that ends the
/// poller or just one message.
/// </remarks>
/// <param name="Ok"><see langword="true"/> when the Bot API accepted the call.</param>
/// <param name="ErrorCode">Telegram error code (<c>400</c>, <c>403</c>, <c>409</c>, <c>429</c>, …).</param>
/// <param name="Description">Short description sent by Telegram, useful for the status line.</param>
/// <param name="RetryAfter">Seconds to wait, reported with a <c>429</c> (rate limit) response.</param>
public sealed record TelegramBotResult(
    bool Ok,
    int? ErrorCode = null,
    string? Description = null,
    int? RetryAfter = null)
{
    /// <summary>Gets a successful result.</summary>
    public static TelegramBotResult Success { get; } = new(true);

    /// <summary>Gets a value indicating whether the failure was a rate limit response.</summary>
    public bool IsRateLimited => ErrorCode == 429;

    /// <summary>Gets a value indicating whether another poller is already running for this token.</summary>
    public bool IsConflict => ErrorCode == 409;

    /// <summary>Creates a failure result.</summary>
    /// <param name="errorCode">Telegram error code.</param>
    /// <param name="description">Description sent by Telegram.</param>
    /// <param name="retryAfter">Seconds to wait for a <c>429</c>.</param>
    /// <returns>A failure the caller can inspect without catching an exception.</returns>
    public static TelegramBotResult Failure(int? errorCode, string? description, int? retryAfter = null)
        => new(false, errorCode, description, retryAfter);
}

/// <summary>
/// Answer of one long-polling <c>getUpdates</c> call: the updates plus the transport outcome.
/// </summary>
/// <param name="Messages">Updates translated into the channel model; empty when nothing arrived.</param>
/// <param name="Result">Outcome of the call itself.</param>
public sealed record TelegramPollResult(
    IReadOnlyList<TelegramIncomingMessage> Messages,
    TelegramBotResult Result)
{
    /// <summary>Creates a failed poll result that carries no update.</summary>
    /// <param name="result">The failure.</param>
    /// <returns>A result without messages.</returns>
    public static TelegramPollResult Failed(TelegramBotResult result) => new([], result);
}

/// <summary>
/// Identity of the bot behind the configured token (<c>getMe</c>).
/// </summary>
/// <param name="Id">Bot user id.</param>
/// <param name="UserName">Username without the leading <c>@</c>; empty when Telegram reports none.</param>
/// <param name="FirstName">Display name.</param>
public sealed record TelegramBotIdentity(long Id, string UserName, string FirstName)
{
    /// <summary>Gets the username in the notation a user recognizes.</summary>
    public string Handle => string.IsNullOrWhiteSpace(UserName) ? FirstName : "@" + UserName;
}

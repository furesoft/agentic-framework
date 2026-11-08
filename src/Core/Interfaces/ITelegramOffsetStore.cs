namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Remembers the <c>update_id</c> that was handled last, per bot.
/// </summary>
/// <remarks>
/// Telegram drops an update only after the next <c>getUpdates</c> call asks for a higher offset, so
/// the value has to survive a restart: without it every restart replays the last messages and the
/// agent answers them a second time.
/// </remarks>
public interface ITelegramOffsetStore
{
    /// <summary>Reads the stored offset for a bot.</summary>
    /// <param name="fingerprint">Stable fingerprint of the bot token.</param>
    /// <returns>The last handled update id, or <c>0</c> when nothing was stored yet.</returns>
    long Read(string fingerprint);

    /// <summary>Stores the offset for a bot and persists it immediately.</summary>
    /// <param name="fingerprint">Stable fingerprint of the bot token.</param>
    /// <param name="updateId">The update id that was handled last.</param>
    void Write(string fingerprint, long updateId);
}

using System.Text.Json.Serialization;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Settings of the Telegram channel: credentials, the allow-list and how answers are shaped.
/// </summary>
/// <remarks>
/// The allow-list is a security boundary, not a convenience filter: a bot token is a public address,
/// so anybody who guesses the bot can write to it. An empty list therefore allows nobody.
/// <para>
/// An empty list does not keep the channel from starting: it runs in discovery mode instead. The
/// poller is active, every chat still gets the refusal that names its own id, but nothing is
/// forwarded to the agent. That way a new installation finds its chat id by simply writing to the
/// bot instead of leaving the app to read the id from somewhere else.
/// </para>
/// </remarks>
public sealed class TelegramChannelSettings
{
    /// <summary>Gets or sets the encrypted bot token as written to the settings file.</summary>
    public string? BotTokenProtected { get; set; }

    /// <summary>Gets or sets the bot token for the current run; never written to disk.</summary>
    [JsonIgnore]
    public string? BotToken { get; set; }

    /// <summary>Gets or sets a value indicating whether the channel should run.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the agent that answers Telegram messages; empty means the active agent.</summary>
    public string? AgentId { get; set; }

    /// <summary>
    /// Gets or sets the chats that may talk to the bot. Entries are chat identifiers as Telegram
    /// reports them (negative numbers for groups).
    /// </summary>
    public List<string> AllowedChatIds { get; set; } = [];

    /// <summary>
    /// Gets or sets the approval mode used for Telegram runs. It defaults to
    /// <see cref="ToolApprovalMode.Manual"/>: a chat message comes from a phone, often from a
    /// stranger's hand, so a tool call is not run without an explicit answer.
    /// </summary>
    public ToolApprovalMode ToolApprovalMode { get; set; } = ToolApprovalMode.Manual;

    /// <summary>Gets or sets the base URL of the transcription endpoint, e.g. the local LM Studio.</summary>
    public string? TranscriptionEndpoint { get; set; }

    /// <summary>Gets or sets the model name used for transcription.</summary>
    public string? TranscriptionModel { get; set; }

    /// <summary>Gets or sets the encrypted transcription key.</summary>
    public string? TranscriptionApiKeyProtected { get; set; }

    /// <summary>Gets or sets the transcription key for the current run; never written to disk.</summary>
    [JsonIgnore]
    public string? TranscriptionApiKey { get; set; }

    /// <summary>Gets or sets a value indicating whether answers are also sent as a voice note.</summary>
    public bool ReplyWithVoice { get; set; }

    /// <summary>Gets a value indicating whether a token is available in some form.</summary>
    [JsonIgnore]
    public bool HasToken =>
        !string.IsNullOrWhiteSpace(BotToken) || !string.IsNullOrWhiteSpace(BotTokenProtected);

    /// <summary>Gets a value indicating whether the channel may be started.</summary>
    /// <remarks>An empty allow-list is allowed; the channel then runs in discovery mode.</remarks>
    [JsonIgnore]
    public bool IsReady => Enabled && HasToken;

    /// <summary>
    /// Gets a value indicating whether the channel runs without an allow-list, i.e. only answers
    /// unknown chats with the refusal that names their id.
    /// </summary>
    [JsonIgnore]
    public bool IsDiscoveryMode => IsReady && AllowedChatIds.Count == 0;

    /// <summary>
    /// Stores a token, encrypting it when the host offers protection. A <see langword="null"/> result
    /// from the protector is honoured: the token then stays in memory and the field is cleared.
    /// </summary>
    /// <param name="token">The plain token, or <see langword="null"/> to remove it.</param>
    /// <param name="protector">Protector of the host.</param>
    public void SetBotToken(string? token, ISecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(protector);

        BotToken = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        BotTokenProtected = BotToken is null ? null : protector.Protect(BotToken);
    }

    /// <summary>Reads the token, decrypting the stored value when needed.</summary>
    /// <param name="protector">Protector of the host.</param>
    /// <returns>The plain token, or <see langword="null"/> when none is available.</returns>
    public string? ResolveBotToken(ISecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(protector);

        if (!string.IsNullOrWhiteSpace(BotToken))
        {
            return BotToken;
        }

        return string.IsNullOrWhiteSpace(BotTokenProtected) ? null : protector.Unprotect(BotTokenProtected);
    }

    /// <summary>Stores the transcription key the same way as the bot token.</summary>
    /// <param name="apiKey">The key, or <see langword="null"/> to remove it.</param>
    /// <param name="protector">Protector of the host.</param>
    public void SetTranscriptionApiKey(string? apiKey, ISecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(protector);

        TranscriptionApiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey.Trim();
        TranscriptionApiKeyProtected = TranscriptionApiKey is null ? null : protector.Protect(TranscriptionApiKey);
    }

    /// <summary>Reads the transcription key.</summary>
    /// <param name="protector">Protector of the host.</param>
    /// <returns>The key, or <see langword="null"/> when none is available.</returns>
    public string? ResolveTranscriptionApiKey(ISecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(protector);

        if (!string.IsNullOrWhiteSpace(TranscriptionApiKey))
        {
            return TranscriptionApiKey;
        }

        return string.IsNullOrWhiteSpace(TranscriptionApiKeyProtected)
            ? null
            : protector.Unprotect(TranscriptionApiKeyProtected);
    }

    /// <summary>Checks whether a chat may use the bot.</summary>
    /// <param name="chatId">Chat identifier reported by Telegram.</param>
    /// <returns><see langword="true"/> only when the chat is on the allow-list.</returns>
    public bool IsAllowed(long chatId)
    {
        var candidate = chatId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        return AllowedChatIds.Any(entry =>
            string.Equals(entry?.Trim(), candidate, StringComparison.Ordinal));
    }

    /// <summary>Removes blank entries and duplicates, so a pasted list becomes usable.</summary>
    public void NormalizeAllowedChatIds()
    {
        var cleaned = AllowedChatIds
            .Where(static entry => !string.IsNullOrWhiteSpace(entry))
            .Select(static entry => entry.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        AllowedChatIds = cleaned;
    }
}

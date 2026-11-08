using System;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Lets an agent write into the Telegram chat it is currently answering.
/// </summary>
/// <remarks>
/// <para>
/// The function prefers the running chat: a model that could name any chat would turn the bot into a
/// broadcast channel, so a recipient is only accepted when it resolves to an entry of the channel's
/// allow-list. The allow-list is the security boundary that must not be bypassable by a prompt.
/// </para>
/// <para>
/// The chat of the running Telegram conversation is taken from <see cref="TelegramRunScope"/>, so the
/// same instance works for every chat and nothing has to be re-registered per message. Outside such a
/// run – the desktop chat window, an automation – the caller names an approved chat, or the single
/// approved chat is used. Without any approved chat the function says so instead of guessing one.
/// </para>
/// </remarks>
public sealed class TelegramPlugin
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Telegram";

    private readonly IAppSettingsService _settings;
    private readonly ITelegramBotApiFactory _apiFactory;
    private readonly ISecretProtector _protector;
    private readonly ILocalizationService _localization;
    private readonly ILogger<TelegramPlugin>? _logger;

    /// <summary>Initializes a new instance of the <see cref="TelegramPlugin"/> class.</summary>
    /// <param name="settings">Source of the channel token and the allow-list.</param>
    /// <param name="apiFactory">Creates the Bot API client the message is sent with.</param>
    /// <param name="protector">Unprotects the stored bot token.</param>
    /// <param name="localization">Source of the status texts returned to the model.</param>
    /// <param name="logger">Optional logger; a failed send is still reported to the model.</param>
    public TelegramPlugin(
        IAppSettingsService settings,
        ITelegramBotApiFactory apiFactory,
        ISecretProtector protector,
        ILocalizationService localization,
        ILogger<TelegramPlugin>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(apiFactory);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(localization);

        _settings = settings;
        _apiFactory = apiFactory;
        _protector = protector;
        _localization = localization;
        _logger = logger;
    }

    /// <summary>
    /// Sends a message into the chat that is currently talking to the bot, or into an approved chat
    /// when the call did not come from Telegram.
    /// </summary>
    /// <param name="text">Message text; a small markdown subset is supported.</param>
    /// <param name="recipient">Optional name or id of an approved chat.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    /// <returns>A localized status line the model can report.</returns>
    [KernelFunction("send_telegram_message")]
    [Description("Sends a message to a Telegram chat, for example a status update while a longer task runs. Inside a Telegram conversation the message goes to the chat that is talking to the bot; from the desktop window name one of the approved chats in 'recipient'. Only approved chats can be reached, everything else is refused. Returns after Telegram accepted the message.")]
    public async Task<string> SendMessageAsync(
        [Description("The message to send. Line breaks are kept; a short markdown subset (bold, italic, code) is rendered.")] string text,
        [Description("Optional name or id of an approved Telegram chat, e.g. 'Chris'. Leave empty to answer the chat that is talking to the bot, or the single approved chat when the call did not come from Telegram.")] string? recipient = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return _localization["Telegram.Plugin.Empty"];
        }

        var channel = _settings.Current.Telegram;
        var runningChat = TelegramRunScope.ChatId;
        var answeringTheCurrentChat = runningChat is not null;
        long chatId;

        if (runningChat is { } currentChat)
        {
            chatId = currentChat;
        }
        else
        {
            var allowed = channel.AllowedChats;
            var resolved = ResolveRecipient(allowed, recipient);

            if (resolved is not { } target)
            {
                if (allowed.Count == 0)
                {
                    return _localization["Telegram.Plugin.NoChat"];
                }

                // Naming the approved chats is what lets the model retry with a valid recipient
                // instead of asking the user for a chat id.
                var choices = string.Join(", ", allowed.Select(static chat => chat.Label));

                return string.IsNullOrWhiteSpace(recipient)
                    ? _localization.Get("Telegram.Plugin.NeedRecipient", choices)
                    : _localization.Get("Telegram.Plugin.UnknownRecipient", recipient.Trim(), choices);
            }

            chatId = target;
        }

        var token = channel.ResolveBotToken(_protector);

        if (string.IsNullOrWhiteSpace(token))
        {
            return _localization["Telegram.Plugin.NoToken"];
        }

        // The allow-list stays the boundary: a chat that may not talk to the agent may not be
        // written to by the agent either.
        if (!channel.IsAllowed(chatId))
        {
            _logger?.LogWarning(
                "Der Agent wollte in den nicht freigegebenen Telegram-Chat {ChatId} schreiben.",
                chatId);

            return _localization["Telegram.Plugin.NotAllowed"];
        }

        var chunks = TelegramMarkupConverter.Convert(text);

        try
        {
            using var api = _apiFactory.Create(token);

            // Inside a Telegram conversation the bridge already runs the typing loop; a message the
            // model writes on its own has no run behind it and sets the status itself.
            if (!answeringTheCurrentChat)
            {
                await TelegramTypingIndicator
                    .ShowAsync(api, chatId, _logger, cancellationToken)
                    .ConfigureAwait(false);
            }

            foreach (var chunk in chunks)
            {
                var result = await api
                    .SendMessageAsync(chatId, chunk, cancellationToken)
                    .ConfigureAwait(false);

                if (!result.Ok)
                {
                    _logger?.LogWarning(
                        "Telegram lehnte eine Agent-Nachricht ab ({Code}): {Description}",
                        result.ErrorCode,
                        result.Description);

                    return _localization.Get(
                        "Telegram.Plugin.Failed",
                        result.Description ?? result.ErrorCode?.ToString() ?? string.Empty);
                }
            }

            // Naming the chat confirms a send that the user did not trigger from that chat.
            return answeringTheCurrentChat
                ? _localization["Telegram.Plugin.Sent"]
                : _localization.Get("Telegram.Plugin.SentTo", channel.LabelFor(chatId));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Der Agent konnte keine Telegram-Nachricht senden.");

            return _localization.Get("Telegram.Plugin.Failed", ex.Message);
        }
    }

    /// <summary>Finds the chat to write to when the call did not come from Telegram.</summary>
    /// <param name="allowed">Approved chats of the channel; the only chats that may be reached.</param>
    /// <param name="recipient">Name or id the model asked for, may be empty.</param>
    /// <returns>The chat id, or <see langword="null"/> when nothing unambiguous was found.</returns>
    private static long? ResolveRecipient(IReadOnlyList<TelegramAllowedChat> allowed, string? recipient)
    {
        var requested = recipient?.Trim();

        if (string.IsNullOrEmpty(requested))
        {
            // A single approved chat is the only default that cannot be misunderstood; with two or
            // more the model has to name one, otherwise the message would go to a random recipient.
            return allowed.Count == 1 ? ParseChatId(allowed[0].ChatId) : null;
        }

        foreach (var chat in allowed)
        {
            if (string.Equals(chat.ChatId, requested, StringComparison.Ordinal)
                || string.Equals(chat.Label, requested, StringComparison.OrdinalIgnoreCase))
            {
                return ParseChatId(chat.ChatId);
            }
        }

        return null;
    }

    private static long? ParseChatId(string? chatId)
        => long.TryParse(chatId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
}

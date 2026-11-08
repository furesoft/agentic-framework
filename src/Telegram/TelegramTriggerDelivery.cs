using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Delivers a trigger result to an approved Telegram chat.
/// </summary>
/// <remarks>
/// The channel works without a running poller: it creates a short-lived Bot API client per report,
/// so an automation that fires while the bridge is stopped still reaches the user. A chat that is
/// not on the allow-list is refused here as well - the allow-list is the only gate of the channel,
/// and a delivery must not become a way around it.
/// </remarks>
public sealed class TelegramTriggerDelivery : ITriggerDelivery
{
    private readonly IAppSettingsService _settings;
    private readonly ITelegramBotApiFactory _factory;
    private readonly ISecretProtector _protector;
    private readonly ILocalizationService _localization;
    private readonly ILogger<TelegramTriggerDelivery>? _logger;

    /// <summary>Initializes a new instance of the <see cref="TelegramTriggerDelivery"/> class.</summary>
    /// <param name="settings">Settings that hold the allow-list and the token.</param>
    /// <param name="factory">Factory of the Bot API clients.</param>
    /// <param name="protector">Protector of the stored token.</param>
    /// <param name="localization">Localization service.</param>
    /// <param name="logger">Optional logger.</param>
    public TelegramTriggerDelivery(
        IAppSettingsService settings,
        ITelegramBotApiFactory factory,
        ISecretProtector protector,
        ILocalizationService localization,
        ILogger<TelegramTriggerDelivery>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(localization);

        _settings = settings;
        _factory = factory;
        _protector = protector;
        _localization = localization;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> DeliverAsync(
        string target,
        string title,
        string message,
        CancellationToken cancellationToken = default)
    {
        var channel = _settings.Current.Telegram;

        if (TriggerDeliveryTarget.IsTelegramAllChats(target))
        {
            var chats = channel.AllowedChats;

            if (chats.Count == 0)
            {
                _logger?.LogWarning(
                    "Ein Trigger-Ergebnis sollte an alle Chats gehen, aber die Freigabeliste ist leer.");
                return false;
            }

            var allSent = true;

            foreach (var chat in chats)
            {
                if (!long.TryParse(chat.ChatId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var chatId))
                {
                    continue;
                }

                var sent = await DeliverToChatAsync(channel, chatId, title, message, cancellationToken)
                    .ConfigureAwait(false);
                allSent &= sent;
            }

            return allSent;
        }

        if (!TriggerDeliveryTarget.TryParseTelegram(target, out var chatIdText))
        {
            return false;
        }

        var singleChatId = long.Parse(chatIdText, CultureInfo.InvariantCulture);

        return await DeliverToChatAsync(channel, singleChatId, title, message, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Sends one report to a single approved chat.</summary>
    private async Task<bool> DeliverToChatAsync(
        TelegramChannelSettings channel,
        long chatId,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        if (!channel.IsAllowed(chatId))
        {
            _logger?.LogWarning(
                "Ein Trigger-Ergebnis sollte an den nicht freigegebenen Chat {ChatId} gehen.", chatId);
            return false;
        }

        var token = channel.ResolveBotToken(_protector);

        if (string.IsNullOrWhiteSpace(token))
        {
            _logger?.LogWarning("Ein Trigger-Ergebnis konnte nicht gesendet werden: kein Bot-Token.");
            return false;
        }

        // The report is built as markdown so the answer of the agent keeps its formatting; the
        // converter turns it into Telegram HTML and splits it at the length limit. A report without
        // a title is passed through as the bare message, so a trigger result reads like a plain
        // message instead of a notification about an automation.
        var markdown = string.IsNullOrWhiteSpace(title)
            ? message
            : $"**{title}**{Environment.NewLine}{Environment.NewLine}{message}";

        using var api = _factory.Create(token);

        // A report that no conversation asked for appears unannounced otherwise.
        await TelegramTypingIndicator
            .ShowAsync(api, chatId, _logger, cancellationToken)
            .ConfigureAwait(false);

        foreach (var chunk in TelegramMarkupConverter.Convert(markdown))
        {
            var result = await api.SendMessageAsync(chatId, chunk, cancellationToken).ConfigureAwait(false);

            if (!result.Ok)
            {
                _logger?.LogWarning(
                    "Ein Trigger-Ergebnis wurde von Telegram abgelehnt ({Code}): {Description}",
                    result.ErrorCode,
                    result.Description);
                return false;
            }
        }

        return true;
    }
}

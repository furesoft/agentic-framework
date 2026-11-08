using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Telegram;

/// <summary>
/// Lets an agent write into the Telegram chat it is currently answering.
/// </summary>
/// <remarks>
/// <para>
/// The function is deliberately bound to the running chat instead of taking a chat id: a model that
/// could name any chat would turn the bot into a broadcast channel, and the allow-list of the channel
/// is the security boundary that must not be bypassable by a prompt. Outside a Telegram run there is
/// no chat to write to, and the function says so instead of guessing one.
/// </para>
/// <para>
/// The chat is taken from <see cref="TelegramRunScope"/>, so the same instance works for every chat
/// and nothing has to be re-registered per message.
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
    /// Sends a message into the chat that is currently talking to the bot.
    /// </summary>
    /// <param name="text">Message text; a small markdown subset is supported.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    /// <returns>A localized status line the model can report.</returns>
    [KernelFunction("send_telegram_message")]
    [Description("Sends a message to the Telegram chat that is currently talking to the bot, for example a status update while a longer task runs. Use it only when the request came in over Telegram; outside a Telegram conversation the call fails and says so. Returns immediately after the message was accepted by Telegram.")]
    public async Task<string> SendMessageAsync(
        [Description("The message to send. Line breaks are kept; a short markdown subset (bold, italic, code) is rendered.")] string text,
        CancellationToken cancellationToken = default)
    {
        var chatId = TelegramRunScope.ChatId;

        if (chatId is null)
        {
            return _localization["Telegram.Plugin.NoChat"];
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return _localization["Telegram.Plugin.Empty"];
        }

        var channel = _settings.Current.Telegram;
        var token = channel.ResolveBotToken(_protector);

        if (string.IsNullOrWhiteSpace(token))
        {
            return _localization["Telegram.Plugin.NoToken"];
        }

        // The allow-list stays the boundary: a chat that may not talk to the agent may not be
        // written to by the agent either.
        if (!channel.IsAllowed(chatId.Value))
        {
            _logger?.LogWarning(
                "Der Agent wollte in den nicht freigegebenen Telegram-Chat {ChatId} schreiben.",
                chatId.Value);

            return _localization["Telegram.Plugin.NotAllowed"];
        }

        var chunks = TelegramMarkupConverter.Convert(text);

        try
        {
            using var api = _apiFactory.Create(token);

            foreach (var chunk in chunks)
            {
                var result = await api
                    .SendMessageAsync(chatId.Value, chunk, cancellationToken)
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

            return _localization["Telegram.Plugin.Sent"];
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
}

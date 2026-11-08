using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Telegram;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Tests for the typing status that precedes a message the agent writes on its own.
/// </summary>
public sealed class TelegramTypingIndicatorTests
{
    [Fact]
    public async Task ShowAsync_ReportsATypingStatusForTheChat()
    {
        var api = new RecordingApi();

        await TelegramTypingIndicator.ShowAsync(api, 42, logger: null, CancellationToken.None, TimeSpan.Zero);

        Assert.Equal(["typing:42"], api.Calls);
    }

    [Fact]
    public async Task ShowAsync_WaitsBeforeTheMessageSoTheStatusIsVisible()
    {
        var api = new RecordingApi();
        var leadTime = TimeSpan.FromMilliseconds(80);
        var started = DateTimeOffset.UtcNow;

        await TelegramTypingIndicator.ShowAsync(api, 42, logger: null, CancellationToken.None, leadTime);

        Assert.True(
            DateTimeOffset.UtcNow - started >= leadTime,
            "Der Status muss vor der Nachricht kurz sichtbar sein.");
    }

    [Fact]
    public async Task ShowAsync_WhenTelegramRejectsTheStatus_StaysSilent()
    {
        var api = new RecordingApi { ChatActionResult = TelegramBotResult.Failure(400, "chat not found") };

        await TelegramTypingIndicator.ShowAsync(api, 42, logger: null, CancellationToken.None, TimeSpan.Zero);

        Assert.Equal(["typing:42"], api.Calls);
    }

    [Fact]
    public async Task ShowAsync_WhenTheStatusCallThrows_DoesNotBlockTheMessage()
    {
        var api = new RecordingApi { ChatActionError = new HttpRequestException("offline") };

        await TelegramTypingIndicator.ShowAsync(api, 42, logger: null, CancellationToken.None, TimeSpan.Zero);

        Assert.Equal(["typing:42"], api.Calls);
    }

    [Fact]
    public async Task SendMessageAsync_OutsideATelegramRun_SetsTheStatusBeforeTheMessage()
    {
        var (plugin, api) = CreatePlugin();

        await plugin.SendMessageAsync("hallo");

        Assert.Equal(2, api.Calls.Count);
        Assert.Equal("typing:7", api.Calls[0]);
        Assert.StartsWith("message:7:", api.Calls[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendMessageAsync_InsideATelegramRun_LeavesTheStatusToTheBridgesLoop()
    {
        var (plugin, api) = CreatePlugin();

        using (TelegramRunScope.Begin(7))
        {
            await plugin.SendMessageAsync("hallo");
        }

        Assert.All(api.Calls, call => Assert.StartsWith("message:", call, StringComparison.Ordinal));
    }

    private static (TelegramPlugin Plugin, RecordingApi Api) CreatePlugin()
    {
        var settings = new FakeSettingsService();
        settings.Current.Telegram.SetBotToken("123:abc", new IdentityProtector());
        settings.Current.Telegram.Approve(7, "Chris");

        var api = new RecordingApi();
        var factory = new StaticApiFactory(api);

        return (
            new TelegramPlugin(settings, factory, new IdentityProtector(), new EchoLocalizationService()),
            api);
    }

    private sealed class StaticApiFactory : ITelegramBotApiFactory
    {
        private readonly ITelegramBotApi _api;

        public StaticApiFactory(ITelegramBotApi api) => _api = api;

        public ITelegramBotApi Create(string token) => _api;
    }

    /// <summary>Client that records the calls instead of talking to Telegram.</summary>
    private sealed class RecordingApi : ITelegramBotApi
    {
        public List<string> Calls { get; } = [];

        public TelegramBotResult ChatActionResult { get; set; } = TelegramBotResult.Success;

        public Exception? ChatActionError { get; set; }

        public string TokenFingerprint => "test";

        public Task<TelegramBotResult> SendChatActionAsync(
            long chatId,
            string action,
            CancellationToken cancellationToken = default)
        {
            Calls.Add($"{action}:{chatId}");

            return ChatActionError is { } error
                ? Task.FromException<TelegramBotResult>(error)
                : Task.FromResult(ChatActionResult);
        }

        public Task<TelegramBotResult> SendMessageAsync(
            long chatId,
            string html,
            CancellationToken cancellationToken = default,
            Action<long>? onSent = null,
            IReadOnlyList<TelegramInlineButton>? buttons = null)
        {
            Calls.Add($"message:{chatId}:{html}");
            onSent?.Invoke(1);

            return Task.FromResult(TelegramBotResult.Success);
        }

        public Task<TelegramPollResult> GetUpdatesAsync(long offset, int timeoutSeconds, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TelegramBotResult> DeleteWebhookAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TelegramBotIdentity?> GetMeAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TelegramBotResult> EditMessageTextAsync(
            long chatId,
            long messageId,
            string html,
            CancellationToken cancellationToken = default,
            IReadOnlyList<TelegramInlineButton>? buttons = null) =>
            throw new NotSupportedException();

        public Task<TelegramBotResult> SendPhotoAsync(
            long chatId,
            Stream photo,
            string fileName,
            string? caption,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TelegramBotResult> SendVoiceAsync(
            long chatId,
            Stream voice,
            string fileName,
            string? caption,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TelegramBotResult> SendAudioAsync(
            long chatId,
            Stream audio,
            string fileName,
            string? caption,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<TelegramBotResult> AnswerCallbackQueryAsync(
            string callbackQueryId,
            string? text,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<byte[]?> DownloadFileAsync(string fileId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void Dispose()
        {
        }
    }

    /// <summary>Protector that stores the text as is.</summary>
    private sealed class IdentityProtector : ISecretProtector
    {
        public bool IsAvailable => true;

        public string? Protect(string? plainText) => plainText;

        public string? Unprotect(string? protectedText) => protectedText;
    }

    private sealed class FakeSettingsService : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "telegram-typing-tests.json");

        public void Load()
        {
        }

        public void Save()
        {
        }
    }

    /// <summary>Localization stub that keeps the key so assertions stay language independent.</summary>
    private sealed class EchoLocalizationService : ILocalizationService
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        public string this[string key] => key;

        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;

        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.InvariantCulture];

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(CultureInfo culture) => CultureChanged?.Invoke(
            this,
            new CultureChangedEventArgs(culture));

        public string Get(string key, params object?[] arguments) =>
            arguments.Length == 0
                ? key
                : key + ":" + string.Join(",", arguments);
    }
}

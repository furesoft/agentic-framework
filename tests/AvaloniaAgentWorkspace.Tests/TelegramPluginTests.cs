using System;
using System.Globalization;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Telegram;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the guard rails of the Telegram kernel function: it may only write into the chat that is
/// currently talking to the bot, and only when that chat is on the allow-list.
/// </summary>
public sealed class TelegramPluginTests
{
    [Fact]
    public async Task SendMessageAsync_OutsideATelegramRun_RefusesToGuessAChat()
    {
        var plugin = CreatePlugin(out _, out _);

        var result = await plugin.SendMessageAsync("hallo");

        Assert.Equal("Telegram.Plugin.NoChat", result);
    }

    [Fact]
    public async Task SendMessageAsync_OutsideATelegramRun_UsesTheOnlyApprovedChat()
    {
        var plugin = CreatePlugin(out var channel, out var apiFactory);
        channel.Approve(42, "Chris");

        var result = await plugin.SendMessageAsync("hallo");

        // The allow-list gate was passed; the factory throwing stands in for the actual send.
        Assert.Equal(1, apiFactory.Created);
        Assert.StartsWith("Telegram.Plugin.Failed", result);
    }

    [Fact]
    public async Task SendMessageAsync_OutsideATelegramRun_NeedsARecipientWhenSeveralChatsAreApproved()
    {
        var plugin = CreatePlugin(out var channel, out var apiFactory);
        channel.Approve(42, "Chris");
        channel.Approve(43, "Team");

        var result = await plugin.SendMessageAsync("hallo");

        // The refusal names the choices, so the model can retry instead of guessing.
        Assert.Equal("Telegram.Plugin.NeedRecipient:Chris, Team", result);
        Assert.Equal(0, apiFactory.Created);
    }

    [Fact]
    public async Task SendMessageAsync_OutsideATelegramRun_AcceptsAnApprovedRecipientByName()
    {
        var plugin = CreatePlugin(out var channel, out var apiFactory);
        channel.Approve(42, "Chris");
        channel.Approve(43, "Team");

        var result = await plugin.SendMessageAsync("hallo", "team");

        Assert.Equal(1, apiFactory.Created);
        Assert.StartsWith("Telegram.Plugin.Failed", result);
    }

    [Fact]
    public async Task SendMessageAsync_OutsideATelegramRun_RefusesAnUnknownRecipient()
    {
        var plugin = CreatePlugin(out var channel, out var apiFactory);
        channel.Approve(42, "Chris");

        var result = await plugin.SendMessageAsync("hallo", "Fremder");

        Assert.Equal("Telegram.Plugin.UnknownRecipient:Fremder,Chris", result);        Assert.Equal(0, apiFactory.Created);
    }

    [Fact]
    public async Task SendMessageAsync_InsideATelegramRun_KeepsTheCurrentChat()
    {
        var plugin = CreatePlugin(out var channel, out var apiFactory);
        channel.Approve(42, "Chris");

        using (TelegramRunScope.Begin(42))
        {
            // "Team" is not approved at all: if the recipient had won, the call would be refused.
            var result = await plugin.SendMessageAsync("hallo", "Team");

            Assert.Equal(1, apiFactory.Created);
            Assert.StartsWith("Telegram.Plugin.Failed", result);
        }
    }

    [Fact]
    public async Task SendMessageAsync_WithBlankText_ReportsTheEmptyMessage()
    {
        var plugin = CreatePlugin(out _, out _);

        using (TelegramRunScope.Begin(42))
        {
            var result = await plugin.SendMessageAsync("   ");

            Assert.Equal("Telegram.Plugin.Empty", result);
        }
    }

    [Fact]
    public async Task SendMessageAsync_WithoutAToken_ReportsTheMissingToken()
    {
        var plugin = CreatePlugin(out _, out _, withToken: false);

        using (TelegramRunScope.Begin(42))
        {
            var result = await plugin.SendMessageAsync("hallo");

            Assert.Equal("Telegram.Plugin.NoToken", result);
        }
    }

    [Fact]
    public async Task SendMessageAsync_ForAnUnknownChat_KeepsTheAllowListBoundary()
    {
        var plugin = CreatePlugin(out var channel, out var apiFactory);

        using (TelegramRunScope.Begin(42))
        {
            var result = await plugin.SendMessageAsync("hallo");

            Assert.Equal("Telegram.Plugin.NotAllowed", result);
            Assert.Equal(0, apiFactory.Created);
        }
    }

    [Fact]
    public void RunScope_RestoresThePreviousChatWhenDisposed()
    {
        Assert.Null(TelegramRunScope.ChatId);

        using (TelegramRunScope.Begin(7))
        {
            Assert.Equal(7, TelegramRunScope.ChatId);

            using (TelegramRunScope.Begin(8))
            {
                Assert.Equal(8, TelegramRunScope.ChatId);
            }

            Assert.Equal(7, TelegramRunScope.ChatId);
        }

        Assert.Null(TelegramRunScope.ChatId);
    }

    private static TelegramPlugin CreatePlugin(
        out TelegramChannelSettings channel,
        out CountingApiFactory apiFactory,
        bool withToken = true)
    {
        var settings = new FakeSettingsService();
        channel = settings.Current.Telegram;

        if (withToken)
        {
            channel.SetBotToken("123:abc", new IdentityProtector());
        }

        apiFactory = new CountingApiFactory();

        return new TelegramPlugin(settings, apiFactory, new IdentityProtector(), new EchoLocalizationService());
    }

    /// <summary>Factory whose clients are never expected to be created.</summary>
    private sealed class CountingApiFactory : ITelegramBotApiFactory
    {
        public int Created { get; private set; }

        public ITelegramBotApi Create(string token)
        {
            Created++;

            throw new NotSupportedException("No message should be sent in these tests.");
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

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "telegram-plugin-tests.json");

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

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Telegram;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the delivery of a trigger result to a channel: the neutral target format, the validation
/// on the trigger, and the guard rails of the Telegram channel.
/// </summary>
public sealed class TriggerDeliveryTests
{
    private static readonly string[] KnownAgents = ["agent-a"];

    [Fact]
    public void ForTelegram_BuildsTheNeutralTarget()
        => Assert.Equal("telegram:42", TriggerDeliveryTarget.ForTelegram("42"));

    [Fact]
    public void IsValid_AcceptsAnEmptyTarget()
        => Assert.True(TriggerDeliveryTarget.IsValid(null));

    [Theory]
    [InlineData("telegram:42", true)]
    [InlineData("telegram:-1001234567890", true)]
    [InlineData("telegram:abc", false)]
    [InlineData("telegram:", false)]
    [InlineData("signal:42", false)]
    [InlineData("42", false)]
    public void IsValid_ChecksTheKnownChannels(string target, bool expected)
        => Assert.Equal(expected, TriggerDeliveryTarget.IsValid(target));

    [Fact]
    public void TryParseTelegram_ReturnsTheChatId()
    {
        Assert.True(TriggerDeliveryTarget.TryParseTelegram("telegram:42", out var chatId));
        Assert.Equal("42", chatId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("telegram:abc")]
    [InlineData("telegram:4.2")]
    [InlineData("ignal:42")]
    public void TryParseTelegram_RejectsAnythingElse(string? target)
        => Assert.False(TriggerDeliveryTarget.TryParseTelegram(target, out _));

    [Fact]
    public void ForTelegramAllChats_BuildsTheWildcardTarget()
        => Assert.Equal("telegram:*", TriggerDeliveryTarget.ForTelegramAllChats());

    [Theory]
    [InlineData("telegram:*", true)]
    [InlineData("TELEGRAM:*", true)]
    [InlineData(" telegram: * ", true)]
    [InlineData("telegram:42", false)]
    [InlineData(null, false)]
    [InlineData("signal:*", false)]
    public void IsTelegramAllChats_DetectsTheWildcard(string? target, bool expected)
        => Assert.Equal(expected, TriggerDeliveryTarget.IsTelegramAllChats(target));

    [Fact]
    public void IsValid_AcceptsTheAllChatsTarget()
        => Assert.True(TriggerDeliveryTarget.IsValid(TriggerDeliveryTarget.ForTelegramAllChats()));

    [Fact]
    public void Validate_AcceptsATelegramTarget()
    {
        var trigger = new AgentTrigger
        {
            Name = "Morgenbericht",
            Prompt = "Fasse die News zusammen.",
            Kind = TriggerKind.Startup,
            DeliveryTarget = "telegram:42",
        };

        Assert.Empty(TriggerValidator.Validate(trigger, KnownAgents));
    }

    [Fact]
    public void Validate_ReportsAnUnknownTarget()
    {
        var trigger = new AgentTrigger
        {
            Name = "Morgenbericht",
            Prompt = "Fasse die News zusammen.",
            Kind = TriggerKind.Startup,
            DeliveryTarget = "signal:42",
        };

        var codes = TriggerValidator.Validate(trigger, KnownAgents)
            .Select(static issue => issue.Code)
            .ToList();

        Assert.Contains(TriggerValidationCode.DeliveryTargetInvalid, codes);
    }

    [Fact]
    public async Task TelegramDelivery_RefusesAForeignTarget()
    {
        var delivery = CreateDelivery(out _, out var factory);

        Assert.False(await delivery.DeliverAsync("signal:42", "Titel", "Text"));
        Assert.Equal(0, factory.Created);
    }

    [Fact]
    public async Task TelegramDelivery_RefusesAChatThatIsNotApproved()
    {
        var delivery = CreateDelivery(out var channel, out var factory);
        channel.Approve(7, "Handy");

        Assert.False(await delivery.DeliverAsync("telegram:42", "Titel", "Text"));
        Assert.Equal(0, factory.Created);
    }

    [Fact]
    public async Task TelegramDelivery_ReportsAMissingToken()
    {
        var delivery = CreateDelivery(out var channel, out var factory);
        channel.Approve(42, "Handy");

        Assert.False(await delivery.DeliverAsync("telegram:42", "Titel", "Text"));
        Assert.Equal(0, factory.Created);
    }

    private static TelegramTriggerDelivery CreateDelivery(
        out TelegramChannelSettings channel,
        out CountingApiFactory factory)
    {
        var settings = new FakeSettingsService();
        channel = settings.Current.Telegram;
        factory = new CountingApiFactory();

        return new TelegramTriggerDelivery(
            settings,
            factory,
            new IdentityProtector(),
            new EchoLocalizationService());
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

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "trigger-delivery-tests.json");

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
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        public System.Globalization.CultureInfo CurrentCulture => System.Globalization.CultureInfo.InvariantCulture;

        public System.Collections.Generic.IReadOnlyList<System.Globalization.CultureInfo> AvailableCultures =>
            [System.Globalization.CultureInfo.InvariantCulture];

        public string this[string key] => key;

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(System.Globalization.CultureInfo culture) => CultureChanged?.Invoke(
            this,
            new CultureChangedEventArgs(culture));

        public string Get(string key, params object?[] arguments) =>
            arguments.Length == 0
                ? key
                : key + ":" + string.Join(",", arguments);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Telegram;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the pure translation layer of the Telegram channel: update parsing, command detection,
/// markup conversion and the persisted poll offset.
/// </summary>
public sealed class TelegramSupportTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "tg-tests-" + Guid.NewGuid().ToString("N"));

    public TelegramSupportTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp directory is not worth failing a test run.
        }
    }

    [Fact]
    public void ParseUpdateReadsTextMessage()
    {
        using var document = JsonDocument.Parse("""
        {
          "update_id": 4711,
          "message": {
            "message_id": 3,
            "from": { "id": 99, "first_name": "Ada", "language_code": "de" },
            "chat": { "id": 1234 },
            "text": "Hallo"
          }
        }
        """);

        var message = TelegramUpdateParser.ParseUpdate(document.RootElement);

        Assert.NotNull(message);
        Assert.Equal(4711, message!.UpdateId);
        Assert.Equal(1234, message.ChatId);
        Assert.Equal(99, message.UserId);
        Assert.Equal("Ada", message.UserName);
        Assert.Equal("de", message.LanguageCode);
        Assert.Equal("Hallo", message.Text);
        Assert.Equal(TelegramMediaKind.None, message.Media);
        Assert.False(message.IsCallbackQuery);
    }

    [Fact]
    public void ParseUpdateReadsCallbackQuery()
    {
        using var document = JsonDocument.Parse("""
        {
          "update_id": 5,
          "callback_query": {
            "id": "cb-1",
            "data": "ta:abc:once",
            "from": { "id": 7, "first_name": "Ada" },
            "message": { "chat": { "id": 42 }, "message_id": 8 }
          }
        }
        """);

        var message = TelegramUpdateParser.ParseUpdate(document.RootElement);

        Assert.NotNull(message);
        Assert.True(message!.IsCallbackQuery);
        Assert.Equal("cb-1", message.CallbackQueryId);
        Assert.Equal("ta:abc:once", message.CallbackData);
        Assert.Equal(42, message.ChatId);
        Assert.Equal(8, message.CallbackMessageId);
    }

    [Fact]
    public void ParseUpdateReadsModelChoiceCallback()
    {
        using var document = JsonDocument.Parse("""
        {
          "update_id": 6,
          "callback_query": {
            "id": "cb-2",
            "data": "mdl:3",
            "from": { "id": 7, "first_name": "Ada" },
            "message": { "chat": { "id": 42 }, "message_id": 12 }
          }
        }
        """);

        var message = TelegramUpdateParser.ParseUpdate(document.RootElement);

        Assert.NotNull(message);
        Assert.True(message!.IsCallbackQuery);
        Assert.Equal("mdl:3", message.CallbackData);
        Assert.Equal(12, message.CallbackMessageId);
    }

    [Fact]
    public void ParseUpdateDetectsPhotoAndVoice()
    {
        using var document = JsonDocument.Parse("""
        {
          "update_id": 1,
          "message": {
            "chat": { "id": 1 },
            "photo": [
              { "file_id": "small", "file_size": 100 },
              { "file_id": "large", "file_size": 900 }
            ],
            "caption": "Bild"
          }
        }
        """);

        var message = TelegramUpdateParser.ParseUpdate(document.RootElement);

        Assert.NotNull(message);
        Assert.Equal(TelegramMediaKind.Photo, message!.Media);
        Assert.Equal("large", message.FileId);
        Assert.Equal(900, message.FileSize);
        Assert.True(message.IsImage);
        Assert.Equal("Bild", message.EffectiveText);
    }

    [Fact]
    public void ParseUpdatesReturnsEmptyForForeignPayload()
    {
        using var document = JsonDocument.Parse("""{ "ok": true }""");

        Assert.Empty(TelegramUpdateParser.ParseUpdates(document.RootElement));
    }

    [Theory]
    [InlineData("/start", "start")]
    [InlineData("/New@MyBot", "new")]
    [InlineData("  /agent Ada  ", "agent")]
    [InlineData("Hallo", null)]
    [InlineData("/", "")]
    public void CommandIsLowerCasedWithoutBotSuffix(string text, string? expected)
    {
        var message = new TelegramIncomingMessage { Text = text };

        Assert.Equal(expected, message.Command);
    }

    [Fact]
    public void CommandArgumentsSkipTheCommand()
    {
        var message = new TelegramIncomingMessage { Text = "/agent Ada Lovelace" };

        Assert.Equal("Ada Lovelace", message.CommandArguments);
    }

    [Fact]
    public void ParseMapsCommandsAndFallsBackToMessage()
    {
        Assert.Equal(TelegramCommand.Start, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "/start" }));
        Assert.Equal(TelegramCommand.New, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "/new" }));
        Assert.Equal(TelegramCommand.Help, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "/help" }));
        Assert.Equal(TelegramCommand.Model, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "/model" }));
        Assert.Equal(TelegramCommand.Model, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "/models" }));
        Assert.Equal(TelegramCommand.None, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "Hallo" }));
        Assert.Equal(TelegramCommand.None, TelegramCommandParser.Parse(new TelegramIncomingMessage { Text = "/gibtsnicht" }));
    }

    [Fact]
    public void ConvertKeepsShortTextInOneChunk()
    {
        var chunks = TelegramMarkupConverter.Convert("**fett** und `code`");

        Assert.Single(chunks);
        Assert.Equal("<b>fett</b> und <code>code</code>", chunks[0]);
    }

    [Fact]
    public void ConvertSplitsLongTextBelowTheLimit()
    {
        var paragraph = string.Join(' ', Enumerable.Repeat("Wort", 2000));

        var chunks = TelegramMarkupConverter.Convert(paragraph);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.True(chunk.Length <= TelegramMarkupConverter.MaxMessageLength));
    }

    [Fact]
    public void ConvertBalancesAnUnclosedCodeFence()
    {
        var text = "```csharp\nvar x = 1;\n" + string.Join('\n', Enumerable.Repeat("// mehr", 900));

        var chunks = TelegramMarkupConverter.Convert(text);

        Assert.All(chunks, chunk =>
        {
            Assert.True(chunk.Length <= TelegramMarkupConverter.MaxMessageLength);
            Assert.Equal(chunk.Split("<code>").Length, chunk.Split("</code>").Length);
        });
    }

    [Fact]
    public void EscapeNeutralizesHtml()
    {
        Assert.Equal("a &lt;b&gt; &amp; c", TelegramMarkupConverter.Escape("a <b> & c"));
    }

    [Fact]
    public void OffsetStoreRoundTripsPerFingerprint()
    {
        var path = Path.Combine(_directory, "offset.json");
        var store = new TelegramOffsetStore(path);

        Assert.Equal(0, store.Read("bot-a"));

        store.Write("bot-a", 12);
        store.Write("bot-b", 99);

        Assert.Equal(12, store.Read("bot-a"));
        Assert.Equal(99, store.Read("bot-b"));
        Assert.Equal(12, new TelegramOffsetStore(path).Read("bot-a"));
    }

    [Fact]
    public void NormalizeAllowedChatIdsDropsDuplicatesAndGarbage()
    {
        var settings = new TelegramChannelSettings
        {
            AllowedChatIds = ["12", " 12 ", "", "abc", "-100200300", "0"],
        };

        settings.NormalizeAllowedChatIds();

        Assert.Equal(["12", "abc", "-100200300", "0"], settings.AllowedChatIds);
    }

    [Fact]
    public void IsAllowedMatchesNormalizedIds()
    {
        var settings = new TelegramChannelSettings { AllowedChatIds = ["42"] };

        Assert.True(settings.IsAllowed(42));
        Assert.False(settings.IsAllowed(43));
    }

    [Fact]
    public void TokenIsStoredProtectedAndResolvedBack()
    {
        var settings = new TelegramChannelSettings();
        var protector = new ReversingProtector();

        settings.SetBotToken("123:abc", protector);

        Assert.True(settings.HasToken);
        Assert.Equal("123:abc", settings.ResolveBotToken(protector));
        Assert.False(settings.Enabled);
    }

    [Fact]
    public void IsReadyNeedsTokenAndEnabled()
    {
        var protector = new ReversingProtector();
        var settings = new TelegramChannelSettings();
        settings.SetBotToken("123:abc", protector);

        Assert.False(settings.IsReady);

        settings.Enabled = true;
        Assert.True(settings.IsReady);
    }

    [Fact]
    public void EmptyAllowListTurnsOnDiscoveryMode()
    {
        var protector = new ReversingProtector();
        var settings = new TelegramChannelSettings { Enabled = true };
        settings.SetBotToken("123:abc", protector);

        Assert.True(settings.IsDiscoveryMode);
        Assert.False(settings.IsAllowed(42));

        settings.AllowedChatIds.Add("42");
        Assert.False(settings.IsDiscoveryMode);
        Assert.True(settings.IsAllowed(42));
    }

    [Fact]
    public void ApproveAddsChatAndRemembersName()
    {
        var settings = new TelegramChannelSettings();

        settings.Approve(-100200300, "Anna");
        settings.Approve(-100200300, "Anna");

        Assert.Equal(["-100200300"], settings.AllowedChatIds);
        Assert.Equal("Anna", settings.LabelFor(-100200300));
        Assert.Equal([new TelegramAllowedChat("-100200300", "Anna")], settings.AllowedChats);
        Assert.False(settings.IsDiscoveryMode);
    }

    [Fact]
    public void LabelFallsBackToIdentifierWithoutName()
    {
        var settings = new TelegramChannelSettings();
        settings.Approve(7, null);

        Assert.Equal("7", settings.LabelFor(7));
        Assert.Empty(settings.AllowedChatNames);
    }

    [Fact]
    public void RevokeRemovesChatAndItsName()
    {
        var settings = new TelegramChannelSettings();
        settings.Approve(7, "Anna");
        settings.Approve(8, "Bert");

        Assert.True(settings.Revoke("7"));
        Assert.False(settings.Revoke("7"));

        Assert.Equal(["8"], settings.AllowedChatIds);
        Assert.False(settings.AllowedChatNames.ContainsKey("7"));
        Assert.True(settings.IsAllowed(8));
    }

    [Fact]
    public void RevokeRejectsBlankIdentifier()
    {
        var settings = new TelegramChannelSettings();
        settings.Approve(7, "Anna");

        Assert.False(settings.Revoke(null));
        Assert.False(settings.Revoke("  "));
        Assert.True(settings.IsAllowed(7));
    }

    [Fact]
    public void NormalizeAllowedChatIdsPrunesOrphanedNames()
    {
        var settings = new TelegramChannelSettings();
        settings.Approve(7, "Anna");
        settings.Approve(8, "Bert");
        settings.AllowedChatIds.Remove("8");
        settings.AllowedChatIds.Add(" ");

        settings.NormalizeAllowedChatIds();

        Assert.Equal(["7"], settings.AllowedChatIds);
        Assert.Equal(["7"], settings.AllowedChatNames.Keys);
    }

    private sealed class ReversingProtector : ISecretProtector
    {
        public bool IsAvailable => true;

        public string? Protect(string? plainText)
            => plainText is null ? null : new string(plainText.Reverse().ToArray());

        public string? Unprotect(string? protectedText)
            => protectedText is null ? null : new string(protectedText.Reverse().ToArray());
    }
}

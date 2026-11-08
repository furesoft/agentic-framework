using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the decorative status lines shown while an answer is prepared: the rotation must not
/// repeat a phrase before every phrase had its turn, and the timing window keeps short answers
/// free of any status line.
/// </summary>
public sealed class ChatStatusPhraseTests
{
    [Fact]
    public void EveryKindHasAtLeastTwoPhrases()
    {
        foreach (var kind in Enum.GetValues<ChatStatusKind>())
        {
            Assert.True(ChatStatusPhrases.KeysFor(kind).Count >= 2, $"Kind '{kind}' needs at least two phrases.");
        }
    }

    [Fact]
    public void EveryPhraseKeyExistsInBothCatalogs()
    {
        var service = new LocalizationService(new LocalizationOptions());

        foreach (var kind in Enum.GetValues<ChatStatusKind>())
        {
            var keys = ChatStatusPhrases.KeysFor(kind);

            foreach (var culture in new[] { "de", "en" })
            {
                var catalog = service.GetCatalog(culture);

                foreach (var key in keys)
                {
                    Assert.True(catalog.ContainsKey(key), $"Culture '{culture}' is missing '{key}'.");
                    Assert.False(string.IsNullOrWhiteSpace(catalog[key]), $"Culture '{culture}' has an empty '{key}'.");
                }
            }
        }
    }

    [Fact]
    public void OneCycleUsesEveryPhraseExactlyOnce()
    {
        var keys = ChatStatusPhrases.KeysFor(ChatStatusKind.Waiting);
        var rotation = new ChatStatusRotator(new Random(1234));

        var served = Enumerable.Range(0, keys.Count).Select(_ => rotation.Next(ChatStatusKind.Waiting)).ToList();

        Assert.Equal(keys.Count, served.Distinct(StringComparer.Ordinal).Count());
        Assert.All(served, key => Assert.Contains(key, keys));
    }

    [Fact]
    public void NoPhraseRepeatsBeforeEveryPhraseHadItsTurn()
    {
        var keys = ChatStatusPhrases.KeysFor(ChatStatusKind.Waiting);
        var rotation = new ChatStatusRotator(new Random(4711));

        for (var cycle = 0; cycle < 5; cycle++)
        {
            var served = Enumerable.Range(0, keys.Count).Select(_ => rotation.Next(ChatStatusKind.Waiting)).ToList();

            Assert.Equal(keys.Count, served.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void NewCycleDoesNotStartWithThePhraseThatEndedThePreviousOne()
    {
        var keys = ChatStatusPhrases.KeysFor(ChatStatusKind.Waiting);
        var rotation = new ChatStatusRotator(new Random(90210));

        for (var cycle = 0; cycle < 20; cycle++)
        {
            var served = Enumerable.Range(0, keys.Count).Select(_ => rotation.Next(ChatStatusKind.Waiting)).ToList();
            var next = rotation.Next(ChatStatusKind.Waiting);

            Assert.NotEqual(served[^1], next);
        }
    }

    [Fact]
    public void KindsRotateIndependently()
    {
        var rotation = new ChatStatusRotator(new Random(7));

        var waiting = rotation.Next(ChatStatusKind.Waiting);
        var tool = rotation.Next(ChatStatusKind.Tool);

        Assert.Contains(waiting, ChatStatusPhrases.KeysFor(ChatStatusKind.Waiting));
        Assert.Contains(tool, ChatStatusPhrases.KeysFor(ChatStatusKind.Tool));
    }

    [Fact]
    public void FirstDelayHidesStatusLineOfShortAnswers()
    {
        Assert.False(ChatStatusPhrases.ShouldShow(TimeSpan.Zero));
        Assert.False(ChatStatusPhrases.ShouldShow(TimeSpan.FromMilliseconds(350)));
        Assert.False(ChatStatusPhrases.ShouldShow(ChatStatusPhrases.FirstDelay - TimeSpan.FromMilliseconds(1)));
        Assert.True(ChatStatusPhrases.ShouldShow(ChatStatusPhrases.FirstDelay));
        Assert.True(ChatStatusPhrases.ShouldShow(TimeSpan.FromSeconds(3)));
    }

    [Fact]
    public void FirstPhraseWaitsForTheDelayAndLaterOnesForTheInterval()
    {
        Assert.Equal(ChatStatusPhrases.FirstDelay, ChatStatusPhrases.DelayFor(0));
        Assert.Equal(ChatStatusPhrases.PhraseInterval, ChatStatusPhrases.DelayFor(1));
        Assert.Equal(ChatStatusPhrases.PhraseInterval, ChatStatusPhrases.DelayFor(9));
        Assert.True(ChatStatusPhrases.PhraseInterval > ChatStatusPhrases.FirstDelay);
    }

    [Fact]
    public void EveryKindUsesItsOwnKeyPrefix()
    {
        Assert.All(ChatStatusPhrases.KeysFor(ChatStatusKind.Waiting),
            key => Assert.StartsWith("Chat.Status.Waiting.", key, StringComparison.Ordinal));

        Assert.All(ChatStatusPhrases.KeysFor(ChatStatusKind.Tool),
            key => Assert.StartsWith("Chat.Status.Tool.", key, StringComparison.Ordinal));
    }

    [Fact]
    public void KeysAreUniqueAcrossAllKinds()
    {
        var all = new List<string>();

        foreach (var kind in Enum.GetValues<ChatStatusKind>())
        {
            all.AddRange(ChatStatusPhrases.KeysFor(kind));
        }

        Assert.Equal(all.Count, all.Distinct(StringComparer.Ordinal).Count());
    }
}

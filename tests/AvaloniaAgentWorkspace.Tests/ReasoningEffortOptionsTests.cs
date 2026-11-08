using System.Collections.Generic;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Models;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Guards the contract behind the reasoning selectors: the order of the entries, the caption keys
/// and the tolerance of the persisted values.
/// </summary>
public sealed class ReasoningEffortOptionsTests
{
    [Fact]
    public void SessionList_StartsWithAgentDefault_AndKeepsEnumOrder()
    {
        Assert.Equal(5, ReasoningEffortOptions.ForSession.Count);
        Assert.Null(ReasoningEffortOptions.ForSession[0]);
        Assert.Equal(ReasoningEffortLevel.Off, ReasoningEffortOptions.ForSession[1]);
        Assert.Equal(ReasoningEffortLevel.Low, ReasoningEffortOptions.ForSession[2]);
        Assert.Equal(ReasoningEffortLevel.Medium, ReasoningEffortOptions.ForSession[3]);
        Assert.Equal(ReasoningEffortLevel.High, ReasoningEffortOptions.ForSession[4]);
    }

    [Fact]
    public void AgentList_StartsWithDefault_AndKeepsEnumOrder()
    {
        Assert.Equal(5, ReasoningEffortOptions.ForAgent.Count);
        Assert.Equal(ReasoningEffortLevel.Default, ReasoningEffortOptions.ForAgent[0]);
        Assert.Equal(ReasoningEffortLevel.High, ReasoningEffortOptions.ForAgent[4]);
    }

    [Theory]
    [InlineData(null, "Reasoning.Level.AgentDefault")]
    [InlineData(ReasoningEffortLevel.Default, "Reasoning.Level.Default")]
    [InlineData(ReasoningEffortLevel.Off, "Reasoning.Level.Off")]
    [InlineData(ReasoningEffortLevel.Low, "Reasoning.Level.Low")]
    [InlineData(ReasoningEffortLevel.Medium, "Reasoning.Level.Medium")]
    [InlineData(ReasoningEffortLevel.High, "Reasoning.Level.High")]
    public void CaptionKey_DistinguishesAgentDefaultFromProviderDefault(ReasoningEffortLevel? level, string expected)
        => Assert.Equal(expected, ReasoningEffortOptions.CaptionKey(level));

    [Fact]
    public void SessionIndex_RoundTripsThroughLevelAt()
    {
        foreach (var expected in ReasoningEffortOptions.ForSession)
        {
            var index = ReasoningEffortOptions.SessionIndexOf(expected);

            Assert.Equal(expected, ReasoningEffortOptions.SessionLevelAt(index));
        }
    }

    [Fact]
    public void AgentIndex_RoundTripsThroughLevelAt()
    {
        foreach (var expected in ReasoningEffortOptions.ForAgent)
        {
            var index = ReasoningEffortOptions.AgentIndexOf(expected!.Value);

            Assert.Equal(expected, ReasoningEffortOptions.AgentLevelAt(index));
        }
    }

    [Fact]
    public void IndexOutsideTheList_FallsBackToDefault()
    {
        Assert.Null(ReasoningEffortOptions.SessionLevelAt(-1));
        Assert.Null(ReasoningEffortOptions.SessionLevelAt(99));
        Assert.Equal(ReasoningEffortLevel.Default, ReasoningEffortOptions.AgentLevelAt(-1));
        Assert.Equal(ReasoningEffortLevel.Default, ReasoningEffortOptions.AgentLevelAt(99));
    }

    [Fact]
    public void SessionWithoutOverride_IsAgentDefault_NotProviderDefault()
    {
        var session = ChatSession.CreateEmpty();

        Assert.Null(session.ReasoningEffortOverride);
        Assert.Equal(0, ReasoningEffortOptions.SessionIndexOf(session.ReasoningEffortOverride));
        Assert.Null(ReasoningEffortOptions.SessionLevelAt(0));
    }

    [Fact]
    public void AgentConfig_RoundTripsTheLevel()
    {
        var config = new AgentConfig { ReasoningEffort = ReasoningEffortLevel.Medium };

        var json = JsonSerializer.Serialize(config);
        var restored = JsonSerializer.Deserialize<AgentConfig>(json);

        Assert.NotNull(restored);
        Assert.Equal(ReasoningEffortLevel.Medium, restored!.ReasoningEffort);
    }

    [Fact]
    public void UnknownLevelInJson_FallsBackToDefault()
    {
        const string Json = """
        { "Id": "a", "Name": "n", "SystemPrompt": "", "Model": "m", "ReasoningEffort": "ExtraHigh" }
        """;

        var restored = JsonSerializer.Deserialize<AgentConfig>(Json);

        Assert.NotNull(restored);
        Assert.Equal(ReasoningEffortLevel.Default, restored!.ReasoningEffort);
    }

    [Fact]
    public void SessionOverride_RoundTripsAndSurvivesAsNull()
    {
        var session = ChatSession.CreateEmpty(reasoningEffortOverride: ReasoningEffortLevel.High);

        var json = JsonSerializer.Serialize(session);
        var restored = JsonSerializer.Deserialize<ChatSession>(json);

        Assert.NotNull(restored);
        Assert.Equal(ReasoningEffortLevel.High, restored!.ReasoningEffortOverride);
        Assert.Null(JsonSerializer.Deserialize<ChatSession>(
            JsonSerializer.Serialize(ChatSession.CreateEmpty()))!.ReasoningEffortOverride);
    }

    [Theory]
    [InlineData(ReasoningEffortLevel.Low, "low")]
    [InlineData(ReasoningEffortLevel.Medium, "medium")]
    [InlineData(ReasoningEffortLevel.High, "high")]
    public void SupportedLevels_ProduceWireValues(ReasoningEffortLevel level, string expected)
        => Assert.Equal(expected, ReasoningEffortPolicy.ToWireValue(level));

    [Theory]
    [InlineData(ReasoningEffortLevel.Default)]
    [InlineData(ReasoningEffortLevel.Off)]
    public void NeutralLevels_SendNothing(ReasoningEffortLevel level)
    {
        Assert.Null(ReasoningEffortPolicy.ToWireValue(level));
        Assert.False(ReasoningEffortPolicy.SendsValue(level));
    }

    [Theory]
    [InlineData(ModelProviderKind.OpenRouter)]
    [InlineData(ModelProviderKind.OpenAiCompatible)]
    public void RemoteProviders_SupportTheLevel(ModelProviderKind kind)
    {
        Assert.True(ReasoningEffortPolicy.IsSupportedBy(kind));
        Assert.False(ReasoningEffortPolicy.IsUnsupported(ReasoningEffortLevel.High, kind));
    }

    [Theory]
    [InlineData(ModelProviderKind.LmStudio)]
    [InlineData(ModelProviderKind.Ollama)]
    public void LocalProviders_DoNotSupportTheLevel(ModelProviderKind kind)
    {
        Assert.False(ReasoningEffortPolicy.IsSupportedBy(kind));
        Assert.True(ReasoningEffortPolicy.IsUnsupported(ReasoningEffortLevel.High, kind));
        Assert.False(ReasoningEffortPolicy.IsUnsupported(ReasoningEffortLevel.Default, kind));
        Assert.False(ReasoningEffortPolicy.IsUnsupported(ReasoningEffortLevel.Off, kind));
    }

    [Fact]
    public void EveryCaptionKeyUsedByTheSelectors_IsNullOrPrefixed()
    {
        var keys = new List<string>();

        foreach (var level in ReasoningEffortOptions.ForSession)
        {
            keys.Add(ReasoningEffortOptions.CaptionKey(level));
        }

        foreach (var level in ReasoningEffortOptions.ForAgent)
        {
            keys.Add(ReasoningEffortOptions.CaptionKey(level));
        }

        Assert.All(keys, key => Assert.StartsWith("Reasoning.Level.", key, System.StringComparison.Ordinal));
    }
}

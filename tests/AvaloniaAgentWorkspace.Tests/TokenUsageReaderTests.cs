using System.Collections.Generic;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The cost line of an answer is only as good as the numbers behind it. The tests pin the two
/// rules the chat depends on: a reported usage block is read from every shape a provider uses, and
/// a missing block yields no cost at all instead of a made-up zero.
/// </summary>
public sealed class TokenUsageReaderTests
{
    [Fact]
    public void Read_JsonElement_ReadsPromptAndCompletion()
    {
        using var document = JsonDocument.Parse(
            "{\"prompt_tokens\":120,\"completion_tokens\":34,\"total_tokens\":154}");

        var usage = TokenUsageReader.Read(new Dictionary<string, object?>
        {
            [TokenUsageReader.UsageKey] = document.RootElement,
        });

        Assert.NotNull(usage);
        Assert.Equal(120, usage!.PromptTokens);
        Assert.Equal(34, usage.CompletionTokens);
        Assert.Equal(154, usage.TotalTokens);
    }

    [Fact]
    public void Read_JsonElement_AcceptsInputOutputNaming()
    {
        using var document = JsonDocument.Parse("{\"input_tokens\":7,\"output_tokens\":9}");

        var usage = TokenUsageReader.FromValue(document.RootElement);

        Assert.Equal(new ChatTokenUsage(7, 9), usage);
    }

    [Fact]
    public void Read_Dictionary_IsCaseInsensitive()
    {
        var usage = TokenUsageReader.Read(new Dictionary<string, object?>
        {
            ["usage"] = new Dictionary<string, object?>
            {
                ["Prompt_Tokens"] = 5,
                ["Completion_Tokens"] = 6L,
            },
        });

        Assert.Equal(new ChatTokenUsage(5, 6), usage);
    }

    [Fact]
    public void Read_ObjectWithProperties_ReadsSemanticKernelShape()
    {
        var usage = TokenUsageReader.FromValue(new UsageStub(11, 22));

        Assert.Equal(new ChatTokenUsage(11, 22), usage);
    }

    [Fact]
    public void Read_WithoutUsageBlock_ReturnsNull()
    {
        Assert.Null(TokenUsageReader.Read(null));
        Assert.Null(TokenUsageReader.Read(new Dictionary<string, object?>()));
        Assert.Null(TokenUsageReader.Read(new Dictionary<string, object?> { ["Other"] = 1 }));
        Assert.Null(TokenUsageReader.FromValue("not a usage block"));
    }

    [Fact]
    public void Add_SumsBothSides_AndIgnoresMissingOnes()
    {
        var first = new ChatTokenUsage(10, 20);

        Assert.Equal(new ChatTokenUsage(11, 24), ChatTokenUsage.Add(first, new ChatTokenUsage(1, 4)));
        Assert.Equal(first, ChatTokenUsage.Add(first, null));
        Assert.Equal(first, ChatTokenUsage.Add(null, first));
        Assert.Null(ChatTokenUsage.Add(null, null));
    }

    [Fact]
    public void EstimateCost_UsesReferencePrice()
    {
        var usage = new ChatTokenUsage(1000, 500);
        var pricing = new ModelPricing(PromptPerToken: 0.000001m, CompletionPerToken: 0.000002m);

        Assert.Equal(0.002m, usage.EstimateCost(pricing));
        Assert.Null(usage.EstimateCost(null));
        Assert.Null(usage.EstimateCost(new ModelPricing()));
    }

    /// <summary>Mirrors the public property names Semantic Kernel exposes on its usage type.</summary>
    private sealed record UsageStub(int PromptTokens, int CompletionTokens);
}

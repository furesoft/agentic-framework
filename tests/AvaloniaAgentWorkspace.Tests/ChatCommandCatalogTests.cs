using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the slash commands of the chat: which text is a command, which text is not, how the
/// suggestion list filters and that every described command has its texts in both catalogs.
/// </summary>
public sealed class ChatCommandCatalogTests
{
    [Fact]
    public void EveryCommandHasItsTextsInBothCatalogs()
    {
        var service = new LocalizationService(new LocalizationOptions());

        foreach (var culture in new[] { "de", "en" })
        {
            var catalog = service.GetCatalog(culture);

            foreach (var command in ChatCommandCatalog.All)
            {
                Assert.True(catalog.ContainsKey(command.DescriptionKey), $"{culture}: {command.DescriptionKey} is missing.");
                Assert.True(catalog.ContainsKey(command.UsageKey), $"{culture}: {command.UsageKey} is missing.");
            }
        }
    }

    [Fact]
    public void CommandNamesAreUniqueAndLowerCase()
    {
        var names = ChatCommandCatalog.All.Select(static command => command.Name).ToList();

        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(names, name => Assert.Equal(name.ToLowerInvariant(), name));
    }

    [Theory]
    [InlineData("/compact", "compact", "")]
    [InlineData("/compact extra", "compact", "extra")]
    [InlineData("  /new  ", "new", "")]
    [InlineData("/model llama-3", "model", "llama-3")]
    [InlineData("/MODEL Llama 3 8B", "model", "Llama 3 8B")]
    [InlineData("/help", "help", "")]
    public void KnownCommandsAreParsed(string input, string expectedName, string expectedArgument)
    {
        Assert.True(ChatCommandCatalog.TryParse(input, out var invocation));
        Assert.NotNull(invocation);
        Assert.Equal(expectedName, invocation!.Name);
        Assert.Equal(expectedArgument, invocation.Argument);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hello /compact")]
    [InlineData("/")]
    [InlineData("/ unknown")]
    [InlineData("/nope")]
    public void TextThatIsNoKnownCommandIsNoCommand(string input)
    {
        Assert.False(ChatCommandCatalog.TryParse(input, out var invocation));
        Assert.Null(invocation);
    }

    [Fact]
    public void ArgumentPresenceFollowsTheDescriptor()
    {
        Assert.True(ChatCommandCatalog.TryParse("/model gpt", out var withValue));
        Assert.True(withValue!.HasArgument);

        Assert.True(ChatCommandCatalog.TryParse("/model", out var withoutValue));
        Assert.False(withoutValue!.HasArgument);

        Assert.False(ChatCommandCatalog.Find("compact")!.TakesArgument);
        Assert.True(ChatCommandCatalog.Find("agent")!.TakesArgument);
    }

    [Fact]
    public void AnEmptySlashShowsEveryCommand()
    {
        Assert.Equal(ChatCommandCatalog.All.Count, ChatCommandCatalog.Filter("/").Count);
    }

    [Fact]
    public void TheListFiltersByTheTypedPrefix()
    {
        var matches = ChatCommandCatalog.Filter("/co");

        Assert.Single(matches);
        Assert.Equal("compact", matches[0].Name);
    }

    [Fact]
    public void TheListFiltersIgnoringCase()
    {
        var matches = ChatCommandCatalog.Filter("/MO");

        Assert.Single(matches);
        Assert.Equal("model", matches[0].Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hallo")]
    [InlineData("/model llama")]
    [InlineData("/compact now")]
    [InlineData("/zzz")]
    public void ArgumentsAndPlainTextShowNoList(string input)
    {
        Assert.Empty(ChatCommandCatalog.Filter(input));
    }

    [Fact]
    public void EveryCommandCanBeFoundByName()
    {
        foreach (var command in ChatCommandCatalog.All)
        {
            Assert.Same(command, ChatCommandCatalog.Find(command.Name));
            Assert.Same(command, ChatCommandCatalog.Find("  " + command.Name.ToUpperInvariant() + " "));
        }
    }
}

/// <summary>
/// Covers compacting: the summary is written by the model, it replaces exactly the messages that
/// were handed in, and a failing or empty answer never destroys the history.
/// </summary>
public sealed class ChatCompactionServiceTests
{
    [Fact]
    public async Task CompactSendsHistoryPlusInstructionAndReportsTheCount()
    {
        var kernel = new RecordingKernelService("Zusammenfassung.");
        var service = new ChatCompactionService(kernel);

        var history = new List<ChatMessageModel>
        {
            new() { Role = ChatRole.User, Content = "Hallo" },
            new() { Role = ChatRole.Assistant, Content = "Hi" },
        };

        var result = await service.CompactAsync(history, null, "Fasse zusammen.");

        Assert.NotNull(result);
        Assert.Equal("Zusammenfassung.", result!.Summary);
        Assert.Equal(2, result.ReplacedMessageCount);

        // The instruction is the last turn and does not overwrite the history it summarizes.
        Assert.Equal(3, kernel.LastHistory!.Count);
        Assert.Equal("Fasse zusammen.", kernel.LastHistory![^1].Content);
        Assert.Equal(ChatRole.User, kernel.LastHistory![^1].Role);
        Assert.Equal(2, history.Count);
    }

    [Fact]
    public async Task CompactPassesTheAgentAndTheToken()
    {
        var kernel = new RecordingKernelService("ok");
        var service = new ChatCompactionService(kernel);
        var agent = new AgentConfig { Id = "a1", Name = "Test" };
        using var cancellation = new CancellationTokenSource();

        var result = await service.CompactAsync(
            [new ChatMessageModel { Role = ChatRole.User, Content = "x" }],
            agent,
            "instructions",
            cancellation.Token);

        Assert.NotNull(result);
        Assert.Same(agent, kernel.LastAgent);
        Assert.Equal(cancellation.Token, kernel.LastToken);
    }

    [Fact]
    public async Task AnEmptyAnswerKeepsTheHistory()
    {
        var service = new ChatCompactionService(new RecordingKernelService("   "));

        var result = await service.CompactAsync(
            [new ChatMessageModel { Role = ChatRole.User, Content = "x" }],
            null,
            "instructions");

        Assert.Null(result);
    }

    [Fact]
    public async Task NothingToCompactIsNotSent()
    {
        var kernel = new RecordingKernelService("never used");
        var service = new ChatCompactionService(kernel);

        Assert.Null(await service.CompactAsync([], null, "instructions"));
        Assert.Null(await service.CompactAsync([new ChatMessageModel()], null, "   "));
        Assert.Null(kernel.LastHistory);
    }

    /// <summary>Kernel double that records what the compaction asked for.</summary>
    private sealed class RecordingKernelService(string answer) : ISemanticKernelService
    {
        public IReadOnlyList<ChatMessageModel>? LastHistory { get; private set; }

        public AgentConfig? LastAgent { get; private set; }

        public CancellationToken LastToken { get; private set; }

        public IReadOnlyList<string> RegisteredPlugins => [];

        public IReadOnlyList<ToolCatalogEntry> RegisteredTools => [];

        public Task<string> SendAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
        {
            LastHistory = history.ToList();
            LastAgent = agent;
            LastToken = cancellationToken;

            return Task.FromResult(answer);
        }

        public IAsyncEnumerable<ChatStreamFragment> StreamAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
            => throw new NotSupportedException();

        public Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public void ResetKernel()
        {
        }

        public void RegisterPlugin(object plugin, string? pluginName = null)
        {
        }

        public void RegisterKernelPlugin(KernelPlugin plugin)
        {
        }

        public bool UnregisterPlugin(string pluginName) => false;
    }
}

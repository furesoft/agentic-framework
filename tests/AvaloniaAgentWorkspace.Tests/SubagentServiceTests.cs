using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class SubagentServiceTests
{
    [Fact]
    public async Task RunAsync_SucceedsAndReportsProgress()
    {
        var caller = CreateCaller();
        var store = new MemoryAgentStore([caller, CreateTarget()]);
        var kernel = new FakeSemanticKernelService("Subagent answer");
        var updates = new List<SubagentRunUpdate>();
        var service = new SubagentService(store, kernel, new EchoLocalization());

        var result = await service.RunAsync(
            new SubagentRequest(caller, "target", "Investigate", 1, "parent"),
            new RecordingProgress<SubagentRunUpdate>(updates.Add));

        Assert.Equal(SubagentRunStatus.Succeeded, result.Status);
        Assert.Equal("Subagent answer", result.EndText);
        Assert.Equal(
            [SubagentRunStatus.Running, SubagentRunStatus.Succeeded],
            updates.Select(update => update.Run.Status));
        Assert.All(updates, update => Assert.Equal(updates[0].Run.Id, update.Run.Id));
        Assert.NotNull(updates[^1].Run.EndedAt);
        Assert.Equal("Investigate", updates[^1].Run.Task);
    }

    [Fact]
    public async Task RunAsync_ReportsNestedRunWithParentAndExecutionDepth()
    {
        var caller = CreateCaller();
        caller.MaxSubagentDepth = 3;
        var service = new SubagentService(
            new MemoryAgentStore([caller, CreateTarget()]),
            new FakeSemanticKernelService("nested answer"),
            new EchoLocalization());
        var updates = new List<SubagentRunUpdate>();

        using (SubagentRunScope.Begin(5))
        using (SubagentRunScope.BeginRun("parent-run", 1))
        {
            await service.RunAsync(
                new SubagentRequest(caller, "target", "Nested task", 1, null),
                new RecordingProgress<SubagentRunUpdate>(updates.Add));
        }

        var run = updates[^1].Run;
        Assert.Equal("parent-run", run.ParentId);
        Assert.Equal(2, run.Depth);
        Assert.Equal(SubagentRunStatus.Succeeded, run.Status);
    }

    [Fact]
    public async Task RunAsync_ReportsThroughActiveRunScope()
    {
        var caller = CreateCaller();
        var service = new SubagentService(
            new MemoryAgentStore([caller, CreateTarget()]),
            new FakeSemanticKernelService("answer"),
            new EchoLocalization());
        var updates = new List<SubagentRunUpdate>();

        using (SubagentRunScope.Begin(5, updates.Add))
        {
            await service.RunAsync(
                new SubagentRequest(caller, "target", "Task", 1, null),
                SubagentRunScope.Progress);
        }

        Assert.Equal(
            [SubagentRunStatus.Running, SubagentRunStatus.Succeeded],
            updates.Select(update => update.Run.Status));
        Assert.Single(updates.Select(update => update.Run.Id).Distinct());
    }

    [Fact]
    public async Task RunAsync_RejectsUnknownAndUnallowedAgents()
    {
        var caller = CreateCaller();
        var store = new MemoryAgentStore([caller, CreateTarget()]);
        var service = new SubagentService(store, new FakeSemanticKernelService(""), new EchoLocalization());

        var unknown = await service.RunAsync(new SubagentRequest(caller, "missing", "Task", 1, null));
        var callerWithoutGrant = CreateCaller();
        callerWithoutGrant.AllowedSubagentIds = [];
        var unallowed = await service.RunAsync(new SubagentRequest(callerWithoutGrant, "target", "Task", 1, null));

        Assert.Equal(SubagentRunStatus.Failed, unknown.Status);
        Assert.Equal(SubagentRunStatus.Failed, unallowed.Status);
    }

    [Fact]
    public async Task RunAsync_RejectsExcessDepthAndBudget()
    {
        var caller = CreateCaller();
        caller.MaxSubagentDepth = 1;
        caller.MaxSubagentsPerAnswer = 1;
        var service = new SubagentService(
            new MemoryAgentStore([caller, CreateTarget()]),
            new FakeSemanticKernelService("ok"),
            new EchoLocalization());

        var depth = await service.RunAsync(new SubagentRequest(caller, "target", "Task", 1, null));
        Assert.Equal(SubagentRunStatus.Failed, depth.Status);

        caller.MaxSubagentDepth = 2;
        using (SubagentRunScope.Begin(1))
        {
            var first = await service.RunAsync(new SubagentRequest(caller, "target", "First", 1, null));
            var second = await service.RunAsync(new SubagentRequest(caller, "target", "Second", 1, null));
            Assert.Equal(SubagentRunStatus.Succeeded, first.Status);
            Assert.Equal(SubagentRunStatus.Failed, second.Status);
        }
    }

    [Fact]
    public void RunScope_RestoresRootStateAndDoesNotLeakBudgetAcrossAnswers()
    {
        using (SubagentRunScope.Begin(1))
        {
            Assert.True(SubagentRunScope.TryReserve(1));

            using (SubagentRunScope.Begin(5))
            {
                Assert.False(SubagentRunScope.TryReserve(5));
            }
        }

        using (SubagentRunScope.Begin(1))
        {
            Assert.True(SubagentRunScope.TryReserve(1));
        }
    }

    [Fact]
    public async Task RunAsync_CancellationReturnsCancelled()
    {
        var caller = CreateCaller();
        var kernel = new FakeSemanticKernelService("slow")
        {
            Delay = TimeSpan.FromSeconds(5),
        };
        var service = new SubagentService(
            new MemoryAgentStore([caller, CreateTarget()]),
            kernel,
            new EchoLocalization());

        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(25));
        var result = await service.RunAsync(
            new SubagentRequest(caller, "target", "Wait", 1, null),
            cancellationToken: cancellation.Token);

        Assert.Equal(SubagentRunStatus.Cancelled, result.Status);
    }

    [Fact]
    public async Task GetAvailableAsync_ReturnsOnlyAllowedAgents()
    {
        var caller = CreateCaller();
        var target = CreateTarget();
        var other = new AgentConfig { Id = "other", Name = "Other" };
        var service = new SubagentService(
            new MemoryAgentStore([caller, target, other]),
            new FakeSemanticKernelService(""),
            new EchoLocalization());

        var available = await service.GetAvailableAsync(caller);

        Assert.Single(available);
        Assert.Equal("target", available[0].Id);
    }

    private static AgentConfig CreateCaller() => new()
    {
        Id = "caller",
        Name = "Caller",
        AllowedSubagentIds = ["target"],
        MaxSubagentDepth = 2,
        MaxSubagentsPerAnswer = 5,
        SubagentTimeoutSeconds = 120,
    };

    private static AgentConfig CreateTarget() => new()
    {
        Id = "target",
        Name = "Target",
    };

    private sealed class MemoryAgentStore : IAgentConfigStore
    {
        private readonly IReadOnlyList<AgentConfig> _agents;

        public MemoryAgentStore(IReadOnlyList<AgentConfig> agents) => _agents = agents;
        public event EventHandler? AgentsChanged;
        public string StorePath => "memory";
        public bool StoreExists => true;
        public IReadOnlyList<AgentConfig> Load() => _agents;
        public void Save(IReadOnlyList<AgentConfig> agents) => throw new NotSupportedException();
    }

    private sealed class RecordingProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    private sealed class EchoLocalization : ILocalizationService
    {
        public string this[string key] => key;
        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;
        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.InvariantCulture];
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<CultureChangedEventArgs>? CultureChanged;
        public void SetCulture(string cultureName) { }
        public void SetCulture(CultureInfo culture) { }
        public string Get(string key, params object?[] arguments)
            => arguments.Length == 0 ? key : string.Format(CultureInfo.InvariantCulture, key, arguments);
    }

    private sealed class FakeSemanticKernelService : ISemanticKernelService
    {
        private readonly string _answer;

        public FakeSemanticKernelService(string answer) => _answer = answer;
        public TimeSpan Delay { get; set; } = TimeSpan.Zero;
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
            => SendAsyncCore(cancellationToken);

        private async Task<string> SendAsyncCore(CancellationToken cancellationToken)
        {
            await Task.Delay(Delay, cancellationToken);
            return _answer;
        }

        public async IAsyncEnumerable<ChatStreamFragment> StreamAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
        {
            await Task.Yield();
            yield return new ChatStreamFragment(Text: _answer);
        }

        public Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(true);
        public void ResetKernel() { }
        public void RegisterPlugin(object plugin, string? pluginName = null) { }
        public void RegisterKernelPlugin(KernelPlugin plugin) { }
        public bool UnregisterPlugin(string pluginName) => true;
    }
}

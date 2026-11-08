using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Behaviour of the MCP server registry: what is persisted, when a plugin is registered and how
/// failures surface as snapshot state instead of exceptions.
/// </summary>
public sealed class McpServerServiceTests
{
    private static McpServerConfiguration StdioConfiguration(string name = "Files") => new()
    {
        Name = name,
        Transport = McpTransportKind.Stdio,
        Command = "npx",
        Arguments = ["-y", "@modelcontextprotocol/server-filesystem"],
        IsEnabled = true,
    };

    [Fact]
    public async Task ConnectAsync_RegistersPluginAndPersistsConfiguration()
    {
        var adapter = FakeAdapter.WithTools(Tool("read_file"), Tool("write_file"));
        var kernel = new RecordingKernelService();
        var settings = new RecordingSettingsService();
        var service = CreateService(kernel, settings, adapter);

        var snapshot = await service.ConnectAsync(StdioConfiguration());

        Assert.Equal(McpConnectionState.Connected, snapshot.State);
        Assert.Equal(2, snapshot.Tools.Count);
        Assert.True(snapshot.IsRegistered);
        Assert.Contains(settings.Current.McpServers, item => item.Name == "Files");
        Assert.Single(kernel.Registered);
        Assert.Equal(1, settings.SaveCount);
        Assert.Equal(McpConnectionState.Connected, Assert.Single(service.Servers).State);
    }

    [Fact]
    public async Task ConnectAsync_WhenAdapterThrows_ReportsFailureWithoutRegisteringPlugin()
    {
        var adapter = FakeAdapter.Failing(new InvalidOperationException("Handshake abgelehnt"));
        var kernel = new RecordingKernelService();
        var settings = new RecordingSettingsService();
        var service = CreateService(kernel, settings, adapter);

        var snapshot = await service.ConnectAsync(StdioConfiguration());

        Assert.Equal(McpConnectionState.Failed, snapshot.State);
        Assert.Equal("Handshake abgelehnt", snapshot.Error);
        Assert.False(snapshot.IsRegistered);
        Assert.Empty(snapshot.Tools);
        Assert.Empty(kernel.Registered);
    }

    [Fact]
    public async Task ConnectAsync_WithSameName_ReplacesThePreviousAdapter()
    {
        var first = FakeAdapter.WithTools(Tool("a"));
        var second = FakeAdapter.WithTools(Tool("b"), Tool("c"));
        var queue = new Queue<FakeAdapter>([first, second]);
        var kernel = new RecordingKernelService();
        var service = new McpServerService(
            new RecordingSettingsService(),
            kernel,
            () => queue.Dequeue());

        await service.ConnectAsync(StdioConfiguration());
        var snapshot = await service.ConnectAsync(StdioConfiguration());

        Assert.True(first.Disposed);
        Assert.Equal(2, snapshot.Tools.Count);
        Assert.Single(service.Servers);
        Assert.Single(kernel.Registered);
        Assert.Contains(kernel.Unregistered, name => name.Length > 0);
    }

    [Fact]
    public async Task DisconnectAsync_UnregistersPluginButKeepsConfiguration()
    {
        var kernel = new RecordingKernelService();
        var settings = new RecordingSettingsService();
        var adapter = FakeAdapter.WithTools(Tool("a"));
        var service = CreateService(kernel, settings, adapter);

        await service.ConnectAsync(StdioConfiguration());
        await service.DisconnectAsync("Files");

        var snapshot = Assert.Single(service.Servers);
        Assert.Equal(McpConnectionState.Disconnected, snapshot.State);
        Assert.False(snapshot.IsRegistered);
        Assert.Empty(snapshot.Tools);
        Assert.Empty(kernel.Registered);
        Assert.Contains(settings.Current.McpServers, item => item.Name == "Files");
    }

    [Fact]
    public async Task RemoveAsync_DeletesServerAndItsConfiguration()
    {
        var kernel = new RecordingKernelService();
        var settings = new RecordingSettingsService();
        var service = CreateService(kernel, settings, FakeAdapter.WithTools(Tool("a")));

        await service.ConnectAsync(StdioConfiguration());
        await service.RemoveAsync("Files");

        Assert.Empty(service.Servers);
        Assert.Empty(settings.Current.McpServers);
        Assert.Empty(kernel.Registered);
    }

    [Fact]
    public async Task TestAsync_ConnectsWithoutPersistingOrRegistering()
    {
        var kernel = new RecordingKernelService();
        var settings = new RecordingSettingsService();
        var adapter = FakeAdapter.WithTools(Tool("a"), Tool("b"));
        var service = CreateService(kernel, settings, adapter);

        var tools = await service.TestAsync(StdioConfiguration());

        Assert.Equal(2, tools.Count);
        Assert.Empty(settings.Current.McpServers);
        Assert.Equal(0, settings.SaveCount);
        Assert.Empty(kernel.Registered);
        Assert.Empty(service.Servers);
        Assert.True(adapter.Disposed);
    }

    [Fact]
    public async Task ConnectEnabledAsync_SkipsDisabledServers()
    {
        var enabled = StdioConfiguration("Enabled");
        var disabled = StdioConfiguration("Disabled");
        disabled.IsEnabled = false;

        var kernel = new RecordingKernelService();
        var settings = new RecordingSettingsService();
        settings.Current.McpServers.Add(enabled);
        settings.Current.McpServers.Add(disabled);

        var created = 0;
        var service = new McpServerService(
            settings,
            kernel,
            () =>
            {
                created++;
                return FakeAdapter.WithTools(Tool("a"));
            });

        await service.ConnectEnabledAsync();

        Assert.Equal(1, created);
        Assert.Equal(McpConnectionState.Connected, Single(service, "Enabled").State);
        Assert.Equal(McpConnectionState.Disconnected, Single(service, "Disabled").State);
    }

    [Fact]
    public async Task ConnectEnabledAsync_ContinuesAfterAnInvalidStoredConfiguration()
    {
        var invalid = new McpServerConfiguration
        {
            Name = "Kaputt",
            Transport = McpTransportKind.Stdio,
            Command = null,
            IsEnabled = true,
        };
        var valid = StdioConfiguration("Gut");

        var settings = new RecordingSettingsService();
        settings.Current.McpServers.Add(invalid);
        settings.Current.McpServers.Add(valid);

        var service = new McpServerService(settings, new RecordingKernelService(), () => FakeAdapter.WithTools());

        await service.ConnectEnabledAsync();

        Assert.Equal(McpConnectionState.Disconnected, Single(service, "Kaputt").State);
        Assert.Equal(McpConnectionState.Connected, Single(service, "Gut").State);
    }

    [Fact]
    public async Task ConnectAsync_ThrowsForStdioWithoutCommand()
    {
        var service = CreateService(new RecordingKernelService(), new RecordingSettingsService(), FakeAdapter.WithTools());

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.ConnectAsync(new McpServerConfiguration
        {
            Name = "OhneBefehl",
            Transport = McpTransportKind.Stdio,
        }));
    }

    [Fact]
    public async Task ConnectAsync_ThrowsForSseWithRelativeUrl()
    {
        var service = CreateService(new RecordingKernelService(), new RecordingSettingsService(), FakeAdapter.WithTools());

        await Assert.ThrowsAsync<ArgumentException>(() => service.ConnectAsync(new McpServerConfiguration
        {
            Name = "UngueltigeUrl",
            Transport = McpTransportKind.Sse,
            Url = "nicht-absolut",
        }));
    }

    [Fact]
    public async Task ServersChanged_IsRaisedForConnectAndRemove()
    {
        var service = CreateService(
            new RecordingKernelService(),
            new RecordingSettingsService(),
            FakeAdapter.WithTools(Tool("a")));

        var raised = 0;
        service.ServersChanged += (_, _) => raised++;

        await service.ConnectAsync(StdioConfiguration());
        await service.RemoveAsync("Files");

        Assert.True(raised >= 3);
    }

    private static McpToolDescriptor Tool(string name) => new(name, null, null);

    private static McpServerSnapshot Single(McpServerService service, string name) =>
        service.Servers.Single(snapshot =>
            string.Equals(snapshot.Configuration.Name, name, StringComparison.OrdinalIgnoreCase));

    private static McpServerService CreateService(
        ISemanticKernelService kernel,
        IAppSettingsService settings,
        params FakeAdapter[] adapters)
    {
        var queue = new Queue<FakeAdapter>(adapters);
        return new McpServerService(settings, kernel, () => queue.Count > 0 ? queue.Dequeue() : FakeAdapter.WithTools());
    }

    /// <summary>Adapter double that reports canned tools or a canned failure.</summary>
    private sealed class FakeAdapter : IMCPServerAdapter
    {
        private readonly IReadOnlyList<McpToolDescriptor> _tools;
        private readonly Exception? _failure;

        private FakeAdapter(IReadOnlyList<McpToolDescriptor> tools, Exception? failure)
        {
            _tools = tools;
            _failure = failure;
        }

        public bool Disposed { get; private set; }

        public string ServerName { get; private set; } = string.Empty;

        public McpConnectionState State { get; private set; } = McpConnectionState.Disconnected;

        public IReadOnlyList<McpToolDescriptor> Tools { get; private set; } = [];

        public static FakeAdapter WithTools(params McpToolDescriptor[] tools) => new(tools, null);

        public static FakeAdapter Failing(Exception failure) => new([], failure);

        public Task<IReadOnlyList<McpToolDescriptor>> ConnectAsync(
            McpServerConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            if (_failure is not null)
            {
                State = McpConnectionState.Failed;
                throw _failure;
            }

            ServerName = configuration.Name;
            State = McpConnectionState.Connected;
            Tools = _tools;
            return Task.FromResult(_tools);
        }

        public Task<string> InvokeToolAsync(
            string toolName,
            IReadOnlyDictionary<string, object?> arguments,
            CancellationToken cancellationToken = default)
            => Task.FromResult("{}");

        public KernelPlugin CreateKernelPlugin(string? pluginName = null)
            => KernelPluginFactory.CreateFromFunctions(
                McpPluginFactory.NormalizePluginName(pluginName ?? ServerName),
                [KernelFunctionFactory.CreateFromMethod(() => "ok", "noop")]);

        public Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            State = McpConnectionState.Disconnected;
            Tools = [];
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Kernel double that records plugin registration.</summary>
    private sealed class RecordingKernelService : ISemanticKernelService
    {
        public List<string> Registered { get; } = [];

        public List<string> Unregistered { get; } = [];

        public IReadOnlyList<string> RegisteredPlugins => Registered;

        public IReadOnlyList<ToolCatalogEntry> RegisteredTools { get; } = [];

        public Task<string> SendAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
            => throw new NotSupportedException();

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
            => Task.FromResult(false);

        public void ResetKernel()
        {
        }

        public void RegisterPlugin(object plugin, string? pluginName = null)
        {
        }

        public void RegisterKernelPlugin(KernelPlugin plugin)
        {
            Registered.RemoveAll(name => string.Equals(name, plugin.Name, StringComparison.OrdinalIgnoreCase));
            Registered.Add(plugin.Name);
        }

        public bool UnregisterPlugin(string pluginName)
        {
            Unregistered.Add(pluginName);
            return Registered.RemoveAll(name => string.Equals(name, pluginName, StringComparison.OrdinalIgnoreCase)) > 0;
        }
    }

    /// <summary>Settings double with an in-memory catalog and a save counter.</summary>
    private sealed class RecordingSettingsService : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public int SaveCount { get; private set; }

        public string SettingsPath => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "appsettings.user.json");

        public void Load()
        {
        }

        public void Save() => SaveCount++;
    }
}

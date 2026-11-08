using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Owns the MCP servers of the user: one adapter per server, the discovered tools and their
/// registration with Semantic Kernel. Configurations live in the app settings, so a restart only
/// has to reconnect — the tools themselves are always rediscovered.
/// </summary>
/// <remarks>
/// Every mutation runs behind one semaphore. <see cref="Servers"/> is read from the UI thread while
/// a connect may still be running, so snapshots are built under a separate, short-lived lock and
/// never block on an ongoing handshake.
/// </remarks>
public sealed class McpServerService : IMcpServerService
{
    private readonly IAppSettingsService _settings;
    private readonly ISemanticKernelService _kernel;
    private readonly Func<IMCPServerAdapter> _adapterFactory;
    private readonly ILogger<McpServerService>? _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _sync = new();
    private readonly Dictionary<string, ServerEntry> _servers = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="settings">Persists the server configurations.</param>
    /// <param name="kernel">Receives the tool plugins of connected servers.</param>
    /// <param name="adapterFactory">
    /// Creates a fresh adapter per connection attempt; adapters are single-use.
    /// </param>
    /// <param name="logger">Optional logger.</param>
    public McpServerService(
        IAppSettingsService settings,
        ISemanticKernelService kernel,
        Func<IMCPServerAdapter> adapterFactory,
        ILogger<McpServerService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(adapterFactory);

        _settings = settings;
        _kernel = kernel;
        _adapterFactory = adapterFactory;
        _logger = logger;

        foreach (var configuration in _settings.Current.McpServers)
        {
            if (string.IsNullOrWhiteSpace(configuration.Name))
            {
                continue;
            }

            _servers[configuration.Name] = new ServerEntry(configuration);
        }
    }

    /// <inheritdoc />
    public event EventHandler? ServersChanged;

    /// <inheritdoc />
    public IReadOnlyList<McpServerSnapshot> Servers
    {
        get
        {
            lock (_sync)
            {
                return _servers.Values
                    .Select(static entry => entry.ToSnapshot())
                    .OrderBy(static snapshot => snapshot.Configuration.Name, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }
    }

    /// <inheritdoc />
    public async Task<McpServerSnapshot> ConnectAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        Validate(configuration);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var entry = GetOrCreate(configuration);

            // A reconnect of an already running server has to drop the old adapter first; the
            // protocol client cannot be reused after a failed handshake.
            await DisconnectEntryAsync(entry, cancellationToken).ConfigureAwait(false);

            var adapter = _adapterFactory();
            entry.Adapter = adapter;
            entry.State = McpConnectionState.Connecting;
            entry.Error = null;
            RaiseChanged();

            try
            {
                entry.Tools = await adapter.ConnectAsync(configuration, cancellationToken).ConfigureAwait(false);
                entry.State = McpConnectionState.Connected;

                var pluginName = McpPluginFactory.NormalizePluginName("Mcp_" + configuration.Name);
                KernelPlugin plugin = adapter.CreateKernelPlugin(pluginName);

                _kernel.RegisterKernelPlugin(plugin);
                entry.PluginName = plugin.Name;

                _logger?.LogInformation(
                    "MCP server '{Server}' connected with {ToolCount} tool(s) as plugin '{Plugin}'.",
                    configuration.Name,
                    entry.Tools.Count,
                    plugin.Name);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                entry.State = McpConnectionState.Failed;
                entry.Error = exception.Message;
                entry.Tools = [];
                entry.PluginName = null;
                _logger?.LogWarning(exception, "Connecting MCP server '{Server}' failed.", configuration.Name);
            }

            Persist(configuration);
            RaiseChanged();
            return Snapshot(entry);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task DisconnectAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_servers.TryGetValue(name, out var entry))
            {
                return;
            }

            await DisconnectEntryAsync(entry, cancellationToken).ConfigureAwait(false);
            RaiseChanged();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_servers.TryGetValue(name, out var entry))
            {
                await DisconnectEntryAsync(entry, cancellationToken).ConfigureAwait(false);
                lock (_sync)
                {
                    _servers.Remove(name);
                }
            }

            var stored = _settings.Current.McpServers;
            stored.RemoveAll(configuration =>
                string.Equals(configuration.Name, name, StringComparison.OrdinalIgnoreCase));

            _settings.Save();
            RaiseChanged();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<McpToolDescriptor>> TestAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        Validate(configuration);

        await using var adapter = _adapterFactory();
        return await adapter.ConnectAsync(configuration, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ConnectEnabledAsync(CancellationToken cancellationToken = default)
    {
        var configurations = _settings.Current.McpServers
            .Where(static configuration =>
                configuration.IsEnabled && !string.IsNullOrWhiteSpace(configuration.Name))
            .ToArray();

        foreach (var configuration in configurations)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await ConnectAsync(configuration, cancellationToken).ConfigureAwait(false);
            }
            catch (ArgumentException exception)
            {
                // A stored configuration can be incomplete after a manual edit of the settings file;
                // the page shows it as broken instead of failing the whole startup.
                _logger?.LogWarning(exception, "Skipping invalid MCP configuration '{Server}'.", configuration.Name);
            }
        }
    }

    private static void Validate(McpServerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(configuration.Name);

        if (configuration.Transport == McpTransportKind.Stdio)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(configuration.Command);
            return;
        }

        if (!Uri.TryCreate(configuration.Url, UriKind.Absolute, out _))
        {
            throw new ArgumentException(
                $"The URL of MCP server '{configuration.Name}' must be absolute.",
                nameof(configuration));
        }
    }

    private ServerEntry GetOrCreate(McpServerConfiguration configuration)
    {
        lock (_sync)
        {
            if (_servers.TryGetValue(configuration.Name, out var existing))
            {
                existing.Configuration = configuration;
                return existing;
            }

            var created = new ServerEntry(configuration);
            _servers[configuration.Name] = created;
            return created;
        }
    }

    private async Task DisconnectEntryAsync(ServerEntry entry, CancellationToken cancellationToken)
    {
        if (entry.PluginName is { } pluginName)
        {
            _kernel.UnregisterPlugin(pluginName);
            entry.PluginName = null;
        }

        var adapter = entry.Adapter;
        entry.Adapter = null;

        if (adapter is not null)
        {
            try
            {
                await adapter.DisconnectAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger?.LogWarning(exception, "Disconnecting MCP server '{Server}' failed.", entry.Configuration.Name);
            }

            try
            {
                await adapter.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logger?.LogDebug(exception, "Disposing the MCP adapter of '{Server}' failed.", entry.Configuration.Name);
            }
        }

        entry.State = McpConnectionState.Disconnected;
        entry.Tools = [];
        entry.Error = null;
    }

    private void Persist(McpServerConfiguration configuration)
    {
        var stored = _settings.Current.McpServers;
        var index = stored.FindIndex(item =>
            string.Equals(item.Name, configuration.Name, StringComparison.OrdinalIgnoreCase));

        if (index >= 0)
        {
            stored[index] = configuration;
        }
        else
        {
            stored.Add(configuration);
        }

        _settings.Save();
    }

    private static McpServerSnapshot Snapshot(ServerEntry entry) => entry.ToSnapshot();

    private void RaiseChanged() => ServersChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Mutable state of one server.</summary>
    private sealed class ServerEntry
    {
        public ServerEntry(McpServerConfiguration configuration) => Configuration = configuration;

        public McpServerConfiguration Configuration { get; set; }

        public IMCPServerAdapter? Adapter { get; set; }

        public McpConnectionState State { get; set; } = McpConnectionState.Disconnected;

        public IReadOnlyList<McpToolDescriptor> Tools { get; set; } = [];

        public string? Error { get; set; }

        public string? PluginName { get; set; }

        public McpServerSnapshot ToSnapshot() => new(
            Configuration,
            State,
            Tools,
            Error,
            PluginName is not null);
    }
}

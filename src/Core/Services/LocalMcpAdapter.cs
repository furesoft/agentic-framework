using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// MCP adapter built on the official client SDK (<c>ModelContextProtocol</c>).
/// Supports local processes over stdio and remote servers over Server-Sent Events.
/// The SDK handles the handshake, the protocol version and JSON-RPC correlation.
/// </summary>
public sealed class LocalMcpAdapter : IMCPServerAdapter
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<LocalMcpAdapter> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private McpClient? _client;
    private McpServerConfiguration? _configuration;
    private IReadOnlyList<McpClientTool> _clientTools = [];
    private IReadOnlyList<McpToolDescriptor> _tools = [];
    private bool _disposed;

    /// <param name="loggerFactory">Optional logger factory for SDK diagnostics and adapter messages.</param>
    public LocalMcpAdapter(ILoggerFactory? loggerFactory = null)
    {
        _loggerFactory = loggerFactory ?? NullLoggerFactory.Instance;
        _logger = _loggerFactory.CreateLogger<LocalMcpAdapter>();
    }

    /// <inheritdoc />
    public string ServerName => _configuration?.Name ?? string.Empty;

    /// <inheritdoc />
    public McpConnectionState State { get; private set; } = McpConnectionState.Disconnected;

    /// <inheritdoc />
    public IReadOnlyList<McpToolDescriptor> Tools => _tools;

    /// <inheritdoc />
    public async Task<IReadOnlyList<McpToolDescriptor>> ConnectAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (State is McpConnectionState.Connected or McpConnectionState.Connecting)
            {
                throw new InvalidOperationException($"Server '{ServerName}' is already connected.");
            }

            _configuration = configuration;
            State = McpConnectionState.Connecting;

            using var timeout = CreateTimeoutSource(configuration, cancellationToken);
            try
            {
                var transport = CreateTransport(configuration);
                var client = await McpClient
                    .CreateAsync(transport, loggerFactory: _loggerFactory, cancellationToken: timeout.Token)
                    .ConfigureAwait(false);

                var discovered = await client.ListToolsAsync(cancellationToken: timeout.Token).ConfigureAwait(false);

                _client = client;
                _clientTools = [.. discovered];
                _tools = discovered.Select(ToDescriptor).ToArray();
                State = McpConnectionState.Connected;

                _logger.LogInformation(
                    "MCP-Server '{ServerName}' verbunden ({Transport}), {ToolCount} Werkzeug(e) gefunden.",
                    ServerName,
                    configuration.Transport,
                    _tools.Count);

                return _tools;
            }
            catch (Exception ex)
            {
                State = McpConnectionState.Failed;
                _clientTools = [];
                _tools = [];
                await DisposeClientAsync().ConfigureAwait(false);

                _logger.LogError(ex, "Verbindung zum MCP-Server '{ServerName}' fehlgeschlagen.", ServerName);
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<string> InvokeToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
        ArgumentNullException.ThrowIfNull(arguments);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var client = _client;
        if (State != McpConnectionState.Connected || client is null)
        {
            throw new InvalidOperationException("Es besteht keine Verbindung zu einem MCP-Server.");
        }

        if (!_tools.Any(tool => string.Equals(tool.Name, toolName, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"Der MCP-Server bietet kein Werkzeug '{toolName}' an.", nameof(toolName));
        }

        var payload = arguments.ToDictionary(
            static pair => pair.Key,
            static pair => pair.Value,
            StringComparer.Ordinal);

        using var timeout = CreateTimeoutSource(_configuration, cancellationToken);
        var result = await client
            .CallToolAsync(toolName, payload, cancellationToken: timeout.Token)
            .ConfigureAwait(false);

        var text = FormatResult(result);
        if (result.IsError == true)
        {
            // Server errors are returned as text so the model can see the message.
            _logger.LogWarning("MCP tool '{ToolName}' reported an error: {Message}", toolName, text);
        }

        return text;
    }

    /// <inheritdoc />
    public KernelPlugin CreateKernelPlugin(string? pluginName = null)
    {
        if (State != McpConnectionState.Connected)
        {
            throw new InvalidOperationException("There is no connection to an MCP server.");
        }

        return McpPluginFactory.Create(
            string.IsNullOrWhiteSpace(pluginName) ? ServerName : pluginName!,
            $"Tools of the MCP server '{ServerName}'.",
            _clientTools);
    }

    /// <inheritdoc />
    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await DisposeClientAsync().ConfigureAwait(false);
            _clientTools = [];
            _tools = [];
            State = McpConnectionState.Disconnected;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await DisposeClientAsync().ConfigureAwait(false);
        _clientTools = [];
        _tools = [];
        State = McpConnectionState.Disconnected;
        _gate.Dispose();
    }

    private async Task DisposeClientAsync()
    {
        if (_client is not { } client)
        {
            return;
        }

        _client = null;

        try
        {
            await client.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MCP client '{ServerName}' could not be shut down cleanly.", ServerName);
        }
    }

    private IClientTransport CreateTransport(McpServerConfiguration configuration) =>
        configuration.Transport switch
        {
            McpTransportKind.Stdio => CreateStdioTransport(configuration),
            McpTransportKind.Sse => CreateSseTransport(configuration),
            _ => throw new NotSupportedException($"Transport '{configuration.Transport}' is not supported."),
        };

    private IClientTransport CreateStdioTransport(McpServerConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.Command))
        {
            throw new ArgumentException(
                "The 'Command' property must be set for the stdio transport.",
                nameof(configuration));
        }

        return new StdioClientTransport(
            new StdioClientTransportOptions
            {
                Name = ResolveName(configuration, configuration.Command!),
                Command = configuration.Command!,
                Arguments = [.. configuration.Arguments],
                WorkingDirectory = string.IsNullOrWhiteSpace(configuration.WorkingDirectory)
                    ? null
                    : configuration.WorkingDirectory,
                EnvironmentVariables = configuration.EnvironmentVariables.ToDictionary(
                    static pair => pair.Key,
                    static pair => (string?)pair.Value,
                    StringComparer.Ordinal),
                InheritEnvironmentVariables = true,
                ShutdownTimeout = ResolveTimeout(configuration),
            },
            _loggerFactory);
    }

    private IClientTransport CreateSseTransport(McpServerConfiguration configuration)
    {
        if (!Uri.TryCreate(configuration.Url, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "The 'Url' property must be an absolute http(s) address for the SSE transport.",
                nameof(configuration));
        }

        return new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Name = ResolveName(configuration, endpoint.Authority),
                Endpoint = endpoint,
                TransportMode = HttpTransportMode.Sse,
                ConnectionTimeout = ResolveTimeout(configuration),
                AdditionalHeaders = new Dictionary<string, string>(configuration.Headers, StringComparer.Ordinal),
            },
            _loggerFactory);
    }

    private static string ResolveName(McpServerConfiguration configuration, string fallback) =>
        string.IsNullOrWhiteSpace(configuration.Name) ? fallback : configuration.Name;

    private static TimeSpan ResolveTimeout(McpServerConfiguration configuration) =>
        TimeSpan.FromSeconds(configuration.TimeoutSeconds > 0 ? configuration.TimeoutSeconds : 30);

    private static CancellationTokenSource CreateTimeoutSource(
        McpServerConfiguration? configuration,
        CancellationToken cancellationToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (configuration is not null)
        {
            source.CancelAfter(ResolveTimeout(configuration));
        }

        return source;
    }

    private static McpToolDescriptor ToDescriptor(McpClientTool tool)
    {
        var schema = tool.ProtocolTool.InputSchema;
        var schemaText = schema.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            ? schema.GetRawText()
            : null;

        return new McpToolDescriptor(tool.Name, tool.Description, schemaText);
    }

    private static string FormatResult(CallToolResult result)
    {
        var builder = new StringBuilder();
        foreach (var block in result.Content)
        {
            if (block is TextContentBlock text)
            {
                if (builder.Length > 0)
                {
                    builder.AppendLine();
                }

                builder.Append(text.Text);
            }
        }

        if (builder.Length > 0)
        {
            return builder.ToString();
        }

        return result.Content.Count == 0
            ? string.Empty
            : $"[{string.Join(", ", result.Content.Select(static block => block.Type))}]";
    }
}

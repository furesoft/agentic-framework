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
/// MCP-Adapter auf Basis des offiziellen Client-SDK (<c>ModelContextProtocol</c>).
/// Unterstützt lokale Prozesse über stdio und entfernte Server über Server-Sent Events.
/// Das SDK übernimmt den Handshake, die Protokollversion und die JSON-RPC-Korrelation.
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

    /// <param name="loggerFactory">Optionale Logger-Fabrik für SDK-Diagnose und Adapter-Meldungen.</param>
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
                throw new InvalidOperationException($"Server '{ServerName}' ist bereits verbunden.");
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
            // Fehler des Servers werden als Text zurückgegeben, damit das Modell die Meldung sieht.
            _logger.LogWarning("MCP-Werkzeug '{ToolName}' meldete einen Fehler: {Message}", toolName, text);
        }

        return text;
    }

    /// <inheritdoc />
    public KernelPlugin CreateKernelPlugin()
    {
        if (State != McpConnectionState.Connected)
        {
            throw new InvalidOperationException("Es besteht keine Verbindung zu einem MCP-Server.");
        }

        return McpPluginFactory.Create(
            ServerName,
            $"Werkzeuge des MCP-Servers '{ServerName}'.",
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
            _logger.LogWarning(ex, "MCP-Client '{ServerName}' konnte nicht sauber beendet werden.", ServerName);
        }
    }

    private IClientTransport CreateTransport(McpServerConfiguration configuration) =>
        configuration.Transport switch
        {
            McpTransportKind.Stdio => CreateStdioTransport(configuration),
            McpTransportKind.Sse => CreateSseTransport(configuration),
            _ => throw new NotSupportedException($"Transport '{configuration.Transport}' wird nicht unterstützt."),
        };

    private IClientTransport CreateStdioTransport(McpServerConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.Command))
        {
            throw new ArgumentException(
                "Für den stdio-Transport muss 'Command' gesetzt sein.",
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
                "Für den SSE-Transport muss 'Url' eine absolute http(s)-Adresse sein.",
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

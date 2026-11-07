using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Transport used to reach an MCP server.</summary>
public enum McpTransportKind
{
    /// <summary>Local process, communication over stdin/stdout.</summary>
    Stdio,

    /// <summary>Remote server, communication over Server-Sent Events (HTTP).</summary>
    Sse,
}

/// <summary>Connection state of an MCP server.</summary>
public enum McpConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Failed,
}

/// <summary>
/// Configuration of an MCP server. Persisted as JSON and translated by the adapter
/// into a connection; the fields are relevant depending on <see cref="Transport"/>.
/// </summary>
public sealed class McpServerConfiguration
{
    /// <summary>Display name and prefix for the Semantic Kernel plugin name.</summary>
    public string Name { get; set; } = string.Empty;

    public McpTransportKind Transport { get; set; } = McpTransportKind.Stdio;

    /// <summary>Executable (only <see cref="McpTransportKind.Stdio"/>).</summary>
    public string? Command { get; set; }

    /// <summary>Arguments for <see cref="Command"/>.</summary>
    public List<string> Arguments { get; set; } = [];

    /// <summary>Working directory of the process (optional).</summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>Additional environment variables for the process (optional).</summary>
    public Dictionary<string, string> EnvironmentVariables { get; set; } = [];

    /// <summary>Base URL of the server (only <see cref="McpTransportKind.Sse"/>).</summary>
    public string? Url { get; set; }

    /// <summary>Additional HTTP headers, e.g. for authentication (only <see cref="McpTransportKind.Sse"/>).</summary>
    public Dictionary<string, string> Headers { get; set; } = [];

    /// <summary>Timeout for connecting and tool calls, in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// A tool offered by the MCP server as reported during the handshake.
/// </summary>
public sealed record McpToolDescriptor(
    string Name,
    string? Description,
    string? InputSchema);

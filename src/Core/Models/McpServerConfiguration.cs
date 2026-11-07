using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Transport, über den ein MCP-Server angesprochen wird.</summary>
public enum McpTransportKind
{
    /// <summary>Lokaler Prozess, Kommunikation über stdin/stdout.</summary>
    Stdio,

    /// <summary>Entfernter Server, Kommunikation über Server-Sent Events (HTTP).</summary>
    Sse,
}

/// <summary>Verbindungszustand eines MCP-Servers.</summary>
public enum McpConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Failed,
}

/// <summary>
/// Konfiguration eines MCP-Servers. Wird persistiert (JSON) und vom Adapter
/// in eine Verbindung übersetzt; die Felder sind je nach <see cref="Transport"/> relevant.
/// </summary>
public sealed class McpServerConfiguration
{
    /// <summary>Anzeigename und gleichzeitig SK-Pluginnamen-Präfix.</summary>
    public string Name { get; set; } = string.Empty;

    public McpTransportKind Transport { get; set; } = McpTransportKind.Stdio;

    /// <summary>Ausführbare Datei (nur <see cref="McpTransportKind.Stdio"/>).</summary>
    public string? Command { get; set; }

    /// <summary>Argumente für <see cref="Command"/>.</summary>
    public List<string> Arguments { get; set; } = [];

    /// <summary>Arbeitsverzeichnis des Prozesses (optional).</summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>Zusätzliche Umgebungsvariablen für den Prozess (optional).</summary>
    public Dictionary<string, string> EnvironmentVariables { get; set; } = [];

    /// <summary>Basis-URL des Servers (nur <see cref="McpTransportKind.Sse"/>).</summary>
    public string? Url { get; set; }

    /// <summary>Zusätzliche HTTP-Header, z. B. für Authentifizierung (nur <see cref="McpTransportKind.Sse"/>).</summary>
    public Dictionary<string, string> Headers { get; set; } = [];

    /// <summary>Zeitlimit für Verbindungsaufbau und Tool-Aufrufe in Sekunden.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// Ein vom MCP-Server angebotenes Werkzeug, wie es der Server im Handshake meldet.
/// </summary>
public sealed record McpToolDescriptor(
    string Name,
    string? Description,
    string? InputSchema);

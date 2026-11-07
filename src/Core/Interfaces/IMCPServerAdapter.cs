using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Übersetzt einen MCP-Server (stdio oder SSE) in eine einheitliche Client-Schnittstelle.
/// Die konkrete Implementierung übernimmt Prozess-/HTTP-Verwaltung und JSON-RPC.
/// </summary>
public interface IMCPServerAdapter : IAsyncDisposable
{
    /// <summary>Name des verbundenen Servers (leer, solange keine Verbindung besteht).</summary>
    string ServerName { get; }

    /// <summary>Aktueller Verbindungszustand.</summary>
    McpConnectionState State { get; }

    /// <summary>Vom Server gemeldete Werkzeuge (leer, solange keine Verbindung besteht).</summary>
    IReadOnlyList<McpToolDescriptor> Tools { get; }

    /// <summary>
    /// Baut die Verbindung auf und liefert die Werkzeuge des Servers.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> ist <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">Es besteht bereits eine Verbindung.</exception>
    Task<IReadOnlyList<McpToolDescriptor>> ConnectAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ruft ein Werkzeug auf und liefert dessen Ergebnis als Text (JSON oder Klartext).
    /// </summary>
    /// <exception cref="InvalidOperationException">Es besteht keine Verbindung.</exception>
    /// <exception cref="ArgumentException">Das Werkzeug ist unbekannt.</exception>
    Task<string> InvokeToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verpackt die Werkzeuge des Servers in ein Semantic-Kernel-Plugin, damit der Kernel
    /// sie wie eigene Plugins aufrufen kann. Die Argumente werden vom SDK übersetzt.
    /// </summary>
    /// <exception cref="InvalidOperationException">Es besteht keine Verbindung.</exception>
    KernelPlugin CreateKernelPlugin();

    /// <summary>Beendet die Verbindung (Prozess bzw. HTTP-Stream) und leert <see cref="Tools"/>.</summary>
    Task DisconnectAsync(CancellationToken cancellationToken = default);
}

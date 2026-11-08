using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Adapts an MCP server (stdio or SSE) to a uniform client abstraction.
/// The concrete implementation owns process/HTTP management and JSON-RPC.
/// </summary>
public interface IMCPServerAdapter : IAsyncDisposable
{
    /// <summary>Name of the connected server (empty while no connection exists).</summary>
    string ServerName { get; }

    /// <summary>Current connection state.</summary>
    McpConnectionState State { get; }

    /// <summary>Tools reported by the server (empty while no connection exists).</summary>
    IReadOnlyList<McpToolDescriptor> Tools { get; }

    /// <summary>
    /// Establishes the connection and returns the tools exposed by the server.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">A connection already exists.</exception>
    Task<IReadOnlyList<McpToolDescriptor>> ConnectAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invokes a tool and returns its result as text (JSON or plain text).
    /// </summary>
    /// <exception cref="InvalidOperationException">No connection exists.</exception>
    /// <exception cref="ArgumentException">The tool is unknown.</exception>
    Task<string> InvokeToolAsync(
        string toolName,
        IReadOnlyDictionary<string, object?> arguments,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Wraps the server's tools in a Semantic Kernel plugin so the kernel can invoke them
    /// like built-in plugins. The SDK translates the arguments.
    /// </summary>
    /// <exception cref="InvalidOperationException">No connection exists.</exception>
    /// <param name="pluginName">
    /// Kernel name for the plugin; defaults to the normalized server name.
    /// </param>
    KernelPlugin CreateKernelPlugin(string? pluginName = null);

    /// <summary>Closes the connection (process or HTTP stream) and clears <see cref="Tools"/>.</summary>
    Task DisconnectAsync(CancellationToken cancellationToken = default);
}

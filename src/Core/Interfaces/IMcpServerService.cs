using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Manages the MCP servers configured by the user: connects them, discovers their tools and keeps
/// them registered with Semantic Kernel, and persists the connection data in the app settings.
/// </summary>
public interface IMcpServerService
{
    /// <summary>Current state of every configured server, ordered by name.</summary>
    IReadOnlyList<McpServerSnapshot> Servers { get; }

    /// <summary>Raised after a server was added, removed or changed its connection state.</summary>
    event EventHandler? ServersChanged;

    /// <summary>
    /// Connects a server, discovers its tools, registers them with the kernel and persists the
    /// configuration. A configuration of the same name is replaced.
    /// </summary>
    /// <param name="configuration">Connection data of the server.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The resulting state. A failed handshake does not throw; the failure is reported as
    /// <see cref="McpConnectionState.Failed"/> together with the error message.
    /// </returns>
    /// <exception cref="ArgumentException">The configuration is incomplete.</exception>
    Task<McpServerSnapshot> ConnectAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>Disconnects a server and unregisters its tools from the kernel.</summary>
    /// <param name="name">Name of the server.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DisconnectAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Disconnects a server, unregisters its tools and removes it from the settings.</summary>
    /// <param name="name">Name of the server.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task RemoveAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Connects a temporary adapter and returns the discovered tools without changing the state or
    /// the saved configuration.
    /// </summary>
    /// <param name="configuration">Connection data of the server.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<McpToolDescriptor>> TestAsync(
        McpServerConfiguration configuration,
        CancellationToken cancellationToken = default);

    /// <summary>Connects every enabled server, e.g. once at application start.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ConnectEnabledAsync(CancellationToken cancellationToken = default);
}

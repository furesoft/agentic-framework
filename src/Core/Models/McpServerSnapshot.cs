using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Immutable view of one configured MCP server at a point in time, as shown on the MCP page.
/// </summary>
/// <param name="Configuration">Connection data of the server.</param>
/// <param name="State">Current connection state.</param>
/// <param name="Tools">Tools reported by the server during the handshake.</param>
/// <param name="Error">Failure message of the last connect attempt, or <see langword="null"/>.</param>
/// <param name="IsRegistered">
/// <see langword="true"/> when the discovered tools are currently registered with the kernel.
/// </param>
public sealed record McpServerSnapshot(
    McpServerConfiguration Configuration,
    McpConnectionState State,
    IReadOnlyList<McpToolDescriptor> Tools,
    string? Error,
    bool IsRegistered);

using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Result of a data query.
/// </summary>
/// <param name="Items">The hits, already limited.</param>
/// <param name="Truncated">
/// <see langword="true"/> when more hits existed than were returned, so the host can tell the model
/// to refine the search instead of silently dropping content.
/// </param>
public sealed record PluginDataResult(IReadOnlyList<PluginDataItem> Items, bool Truncated = false);
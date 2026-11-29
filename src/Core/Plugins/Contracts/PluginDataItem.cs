namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// One compact hit of a data query. It never carries a whole document; the full content is fetched
/// with a separate <c>Get</c> call so a broad search stays cheap.
/// </summary>
/// <param name="Id">Identifier used by a later <c>Get</c> call.</param>
/// <param name="Title">Short title shown to the model.</param>
/// <param name="Snippet">Short excerpt.</param>
public sealed record PluginDataItem(string Id, string Title, string Snippet);
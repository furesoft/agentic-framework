namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// A data request a plugin agent sends through one of its functions. The host validates and limits
/// it before the plugin sees it.
/// </summary>
/// <param name="FunctionName">Function that is being called.</param>
/// <param name="SearchTerm">Optional search term.</param>
/// <param name="ItemId">Optional identifier of a single item for a <c>Get</c> role.</param>
/// <param name="Limit">Requested number of hits; <see langword="null"/> uses the default.</param>
public sealed record PluginDataQuery(
    string FunctionName,
    string? SearchTerm = null,
    string? ItemId = null,
    int? Limit = null);
using System.Globalization;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Request data a plugin receives when it is asked for its agents. It carries no host services, so a
/// plugin can be loaded and queried without knowing the workspace.
/// </summary>
/// <param name="Language">Language of the user interface, when it is known.</param>
/// <param name="SearchTerm">Optional filter the user typed; <see langword="null"/> means "all".</param>
/// <param name="SessionId">Optional identifier of the conversation that triggered the query.</param>
public sealed record PluginAgentContext(
    CultureInfo? Language = null,
    string? SearchTerm = null,
    string? SessionId = null);
namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>Role a plugin function plays in the token-saving data flow.</summary>
public enum PluginAgentFunctionRole
{
    /// <summary>Finds candidates; returns compact hits.</summary>
    Search = 0,

    /// <summary>Returns the full content of one hit by id.</summary>
    Get,

    /// <summary>Changes something on the plugin side.</summary>
    Action,
}

/// <summary>
/// Describes one function of a plugin agent. The host uses it to enforce limits, so a plugin cannot
/// flood the context window even by accident.
/// </summary>
/// <param name="Name">Function name as registered with the kernel.</param>
/// <param name="Role">What the function does.</param>
/// <param name="KeywordHint">Short hint that tells the model when to call it.</param>
/// <param name="DefaultLimit">Default number of hits the function returns.</param>
/// <param name="SnippetLength">Characters per hit handed to the model.</param>
public sealed record PluginAgentFunction(
    string Name,
    PluginAgentFunctionRole Role,
    string? KeywordHint = null,
    int DefaultLimit = 8,
    int SnippetLength = 400);
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Placeholders that are replaced with runtime values when a prompt is composed.
/// The tokens are technical syntax, so they are not localized.
/// </summary>
public static class PromptVariableTokens
{
    /// <summary>Current local date in ISO 8601 form.</summary>
    public const string CurrentDate = "{{current_date}}";

    /// <summary>Name of the operating system user.</summary>
    public const string UserName = "{{user_name}}";

    /// <summary>Plain text currently held by the system clipboard.</summary>
    public const string Clipboard = "{{clipboard}}";

    /// <summary>Names of the plugins registered with the Semantic Kernel.</summary>
    public const string InstalledPlugins = "{{installed_plugins}}";

    /// <summary>Gets all placeholders in the order they are offered in the UI.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        CurrentDate,
        UserName,
        Clipboard,
        InstalledPlugins,
    ];
}

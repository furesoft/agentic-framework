namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// A capability a plugin package declares for itself, beyond the fixed host capabilities of
/// <see cref="PluginPermission"/>. A custom capability is a named, human readable right the plugin
/// wants the user to approve, for example <c>com.example.weather/alerts</c>.
/// </summary>
/// <remarks>
/// The <see cref="Id"/> has to be namespaced with the declaring plugin's id
/// (<c>{pluginId}/{name}</c>). Composed declarations are validated against the package id, so a
/// package can never claim — and therefore never silently inherit the approval of — another
/// package's capability.
/// </remarks>
/// <param name="Id">Namespaced identifier in the form <c>{pluginId}/{name}</c>.</param>
/// <param name="DisplayName">Short, human readable name shown in the consent dialog.</param>
/// <param name="Description">Optional explanation of what the right allows.</param>
/// <param name="IsDestructive">
/// Whether granting the right lets the plugin change or delete something. Destructive rights are
/// highlighted in the dialog.
/// </param>
public readonly record struct PluginCustomPermission(
    string Id,
    string DisplayName,
    string? Description = null,
    bool IsDestructive = false);

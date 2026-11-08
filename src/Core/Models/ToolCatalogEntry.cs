namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One function that is registered with the kernel and can therefore be called by the model.
/// </summary>
/// <remarks>
/// The name is plugin-qualified (<c>Plugin.Funktion</c>) because that is the exact string the tool
/// approval filter compares against. A bare function name would never match a permanent grant.
/// </remarks>
/// <param name="FunctionName">Plugin-qualified name, for example <c>Window.screenshot</c>.</param>
/// <param name="PluginName">Name of the owning plugin.</param>
/// <param name="Description">Description the model reads; may be empty.</param>
/// <param name="IsReadOnly">
/// Whether the tool only reads (see <see cref="ToolSafety"/>). A read-only tool runs without asking
/// the user.
/// </param>
public sealed record ToolCatalogEntry(
    string FunctionName,
    string PluginName,
    string Description,
    bool IsReadOnly);

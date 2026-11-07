namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Optional contract a plugin contributor implements to declare the host capabilities it needs.
/// </summary>
/// <remarks>
/// The declaration is optional so existing plugins keep loading: a contributor that does not
/// implement this interface is treated as <see cref="PluginPermission.None"/>. A package requires
/// the union of what all of its contributors declare, and the host asks the user for approval
/// before the package is activated.
/// </remarks>
public interface IPluginPermissions
{
    /// <summary>Gets the host capabilities the plugin needs to work.</summary>
    PluginPermission Permissions { get; }
}

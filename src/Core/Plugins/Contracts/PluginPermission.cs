using System;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Host capabilities a plugin may need. A plugin declares them through
/// <see cref="IPluginPermissions"/>; the host refuses to activate a plugin package whose declared
/// capabilities the user has not approved yet.
/// </summary>
/// <remarks>
/// The flags are a consent model, not an operating-system sandbox: plugins run in-process inside a
/// collectible load context and therefore share the host's own rights. A declaration only records
/// what the user agrees to up front — the host does not block the APIs a plugin actually calls.
/// </remarks>
[Flags]
public enum PluginPermission
{
    /// <summary>The plugin needs no host capability beyond running in-process.</summary>
    None = 0,

    /// <summary>The plugin reads or writes files outside its own install directory.</summary>
    FileSystem = 1,

    /// <summary>The plugin opens network connections.</summary>
    Network = 2,

    /// <summary>The plugin inspects or changes machine-level state (environment, processes, OS data).</summary>
    System = 4,

    /// <summary>Every capability currently defined; used by plugins that cannot enumerate their needs.</summary>
    All = FileSystem | Network | System,
}

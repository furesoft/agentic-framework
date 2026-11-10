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

    /// <summary>
    /// The plugin creates, changes or deletes scheduled agent tasks (the automation feature), so the
    /// agent can run work later without the user being present.
    /// </summary>
    Scheduling = 8,

    /// <summary>The plugin reads or writes the system clipboard.</summary>
    Clipboard = 16,

    /// <summary>
    /// The plugin inspects the desktop: window titles, window text and screenshots. The most
    /// invasive capability of the set, because a picture of the screen can contain anything.
    /// </summary>
    Screen = 32,

    /// <summary>The plugin enumerates running processes and reads their metadata.</summary>
    Processes = 64,

    /// <summary>
    /// The plugin simulates keyboard input and therefore types into whatever window has the focus.
    /// Separate from <see cref="Screen"/> on purpose: reading the desktop and changing another
    /// application are two very different levels of trust.
    /// </summary>
    Input = 128,

    /// <summary>Every capability currently defined; used by plugins that cannot enumerate their needs.</summary>
    All = FileSystem | Network | System | Scheduling | Clipboard | Screen | Processes | Input,
}

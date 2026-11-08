namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Contributes one plugin to the kernel without the core knowing the module that owns it.
/// </summary>
/// <remarks>
/// The kernel is assembled once, when the container builds the kernel service. A module that lives in
/// its own project (for example the Telegram channel) registers a source instead of being wired in by
/// hand, so the core stays free of references to it and the module can be removed without a code
/// change in the kernel factory.
/// </remarks>
public interface IKernelPluginSource
{
    /// <summary>Gets the name the plugin is registered under.</summary>
    string Name { get; }

    /// <summary>Creates the plugin instance.</summary>
    /// <returns>The object whose <c>[KernelFunction]</c> methods become callable.</returns>
    object CreatePlugin();
}

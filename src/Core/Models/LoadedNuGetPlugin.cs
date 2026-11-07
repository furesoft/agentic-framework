using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Runtime state of a NuGet plugin that is currently loaded into an isolated, collectible
/// assembly load context and registered with the Semantic Kernel.
/// </summary>
public sealed class LoadedNuGetPlugin
{
    /// <summary>NuGet package id the plugin was loaded from.</summary>
    public string PackageId { get; set; } = string.Empty;

    /// <summary>Version of the loaded package.</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Names of every kernel plugin the package contributes, in load order. All of them have to be
    /// kept so unloading can deregister each one from the kernel.
    /// </summary>
    public List<string> PluginNames { get; set; } = [];

    /// <summary>
    /// Primary name the package is registered under in the kernel: the first entry of
    /// <see cref="PluginNames"/>, derived from the plugin id so two plugins of the same package
    /// never collide.
    /// </summary>
    public string PluginName => PluginNames.Count > 0 ? PluginNames[0] : string.Empty;

    /// <summary>Directory the package was extracted to (<c>{plugins}/{id}/{version}</c>).</summary>
    public string InstallDirectory { get; set; } = string.Empty;

    /// <summary>Assembly that declares the plugin's <c>[KernelFunction]</c> methods.</summary>
    public string AssemblyPath { get; set; } = string.Empty;

    /// <summary>Names of the functions the plugin contributes to the kernel.</summary>
    public List<string> FunctionNames { get; set; } = [];

    /// <summary>
    /// Ids of the UI contributors the package registered with the plugin UI registry. Needed to
    /// remove their navigation pages again when the package is unloaded.
    /// </summary>
    public List<string> UiPluginIds { get; set; } = [];

    /// <summary>Host capabilities the package declared and the user approved for this load.</summary>
    public PluginPermission Permissions { get; set; } = PluginPermission.None;
}

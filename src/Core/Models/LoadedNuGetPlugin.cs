using System.Collections.Generic;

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
    /// Name the plugin is registered under in the kernel. Derived from the package id so two
    /// versions of the same package never collide.
    /// </summary>
    public string PluginName { get; set; } = string.Empty;

    /// <summary>Directory the package was extracted to (<c>{plugins}/{id}/{version}</c>).</summary>
    public string InstallDirectory { get; set; } = string.Empty;

    /// <summary>Assembly that declares the plugin's <c>[KernelFunction]</c> methods.</summary>
    public string AssemblyPath { get; set; } = string.Empty;

    /// <summary>Names of the functions the plugin contributes to the kernel.</summary>
    public List<string> FunctionNames { get; set; } = [];
}

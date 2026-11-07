using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A plugin package that has been downloaded and extracted to disk below
/// <c>{DataDirectory}/plugins/{id}/{version}</c>.
/// </summary>
/// <remarks>
/// Composing the assemblies into the application is a later stage; this type only describes what
/// the package manager found on disk.
/// </remarks>
public sealed class InstalledPluginPackage
{
    /// <summary>Package id, normalised to the folder name used on disk.</summary>
    public string PackageId { get; set; } = string.Empty;

    /// <summary>Version, normalised to the folder name used on disk.</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>Directory the package was extracted to.</summary>
    public string InstallDirectory { get; set; } = string.Empty;

    /// <summary>Assemblies contained in the package, in no particular load order.</summary>
    public IReadOnlyList<string> AssemblyPaths { get; set; } = [];
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace AvaloniaAgentWorkspace.Core.Plugins.Composition;

/// <summary>
/// Collectible load context that isolates one plugin from the host and from every other plugin.
/// </summary>
/// <remarks>
/// Shared assemblies (see <see cref="HostSharedAssemblies"/>) are resolved by the host's default
/// context, so contracts keep their identity. Everything else is loaded from the plugin's install
/// directory, which lets two plugins use different versions of the same dependency. The context is
/// collectible: <see cref="System.Runtime.Loader.AssemblyLoadContext.Unload"/> after releasing the
/// last reference makes the assemblies collectable, which is what plugin unloading needs.
/// </remarks>
internal sealed class PluginLoadContext : AssemblyLoadContext
{
    private const string AssemblySearchPattern = "*.dll";

    private readonly IReadOnlyDictionary<string, string> _probePaths;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginLoadContext"/> class.
    /// </summary>
    /// <param name="pluginDirectory">Directory that holds the plugin's assemblies.</param>
    public PluginLoadContext(string pluginDirectory)
        : base(CreateName(pluginDirectory), isCollectible: true)
    {
        _probePaths = BuildProbeMap(pluginDirectory);
    }

    /// <inheritdoc />
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name is null)
        {
            return null;
        }

        // Returning null means "let the default context handle it", which is exactly what shared
        // assemblies need so the host and the plugin agree on the same types.
        if (HostSharedAssemblies.IsShared(assemblyName.Name))
        {
            return null;
        }

        return _probePaths.TryGetValue(assemblyName.Name, out var path)
            ? LoadFromAssemblyPath(path)
            : null;
    }

    private static string CreateName(string pluginDirectory)
    {
        // Runs before the constructor body, so the argument guards live here.
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginDirectory);

        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(pluginDirectory));

        return string.IsNullOrEmpty(name) ? "plugin" : $"plugin:{name}";
    }

    private static IReadOnlyDictionary<string, string> BuildProbeMap(string pluginDirectory)
    {
        var probePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(pluginDirectory))
        {
            return probePaths;
        }

        foreach (var file in Directory.EnumerateFiles(pluginDirectory, AssemblySearchPattern, SearchOption.AllDirectories))
        {
            var assemblyName = Path.GetFileNameWithoutExtension(file);

            // First match wins: a plugin that ships sub folders must not shadow its own root.
            probePaths.TryAdd(assemblyName, file);
        }

        return probePaths;
    }
}

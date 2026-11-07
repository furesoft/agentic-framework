using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Reflection;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Plugins.Composition;

/// <summary>
/// Default <see cref="IPluginCompositionService"/>: loads a package's assemblies into a collectible
/// context and composes its MEF exports.
/// </summary>
public sealed class PluginCompositionService : IPluginCompositionService
{
    private readonly ILogger<PluginCompositionService>? _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginCompositionService"/> class.
    /// </summary>
    /// <param name="logger">Optional logger; composition works without one.</param>
    public PluginCompositionService(ILogger<PluginCompositionService>? logger = null)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public ComposedPlugin Compose(InstalledPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(package);

        var installDirectory = package.InstallDirectory;
        if (string.IsNullOrWhiteSpace(installDirectory) || !Directory.Exists(installDirectory))
        {
            throw new DirectoryNotFoundException(
                $"The install directory '{installDirectory}' of plugin package '{package.PackageId}' does not exist.");
        }

        var assemblyPaths = package.AssemblyPaths
            .Where(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
            .ToArray();

        if (assemblyPaths.Length == 0)
        {
            throw new InvalidOperationException(
                $"The plugin package '{package.PackageId}' contains no loadable assembly.");
        }

        var loadContext = new PluginLoadContext(installDirectory);
        var assemblies = LoadAssemblies(loadContext, assemblyPaths, package.PackageId);

        if (assemblies.Count == 0)
        {
            loadContext.Unload();
            throw new InvalidOperationException(
                $"None of the assemblies of plugin package '{package.PackageId}' could be loaded.");
        }

        CompositionContainer? container = null;

        try
        {
            var catalog = new AggregateCatalog(
                assemblies.Select(assembly => new AssemblyCatalog(assembly)));
            container = new CompositionContainer(catalog);

            var plugins = Discover(container);
            if (plugins.Count == 0)
            {
                throw new InvalidOperationException(
                    $"The plugin package '{package.PackageId}' exports no {nameof(IAgentWorkspacePlugin)}.");
            }

            _logger?.LogInformation(
                "Composed {PluginCount} plugin(s) from package '{PackageId}' {Version}.",
                plugins.Count,
                package.PackageId,
                package.Version);

            var loadedPaths = assemblies
                .Select(assembly => assembly.Location)
                .Where(path => !string.IsNullOrEmpty(path))
                .ToArray();

            return new ComposedPlugin(
                package.PackageId,
                package.Version,
                installDirectory,
                loadedPaths,
                plugins,
                container,
                loadContext);
        }
        catch (Exception exception) when (exception is CompositionException or ReflectionTypeLoadException or TypeLoadException)
        {
            container?.Dispose();
            loadContext.Unload();

            throw new InvalidOperationException(
                $"The plugin package '{package.PackageId}' could not be composed: {exception.Message}",
                exception);
        }
        catch
        {
            // Covers the "no plugin exported" case above: never leak a live load context.
            container?.Dispose();
            loadContext.Unload();
            throw;
        }
    }

    private List<Assembly> LoadAssemblies(
        PluginLoadContext loadContext,
        IReadOnlyList<string> assemblyPaths,
        string packageId)
    {
        var assemblies = new List<Assembly>(assemblyPaths.Count);

        foreach (var assemblyPath in assemblyPaths)
        {
            try
            {
                assemblies.Add(loadContext.LoadFromAssemblyPath(assemblyPath));
            }
            catch (Exception exception) when (exception is BadImageFormatException or FileLoadException)
            {
                // A package may carry native or resource DLLs next to managed ones; those are not
                // plugins and must not abort the whole composition.
                _logger?.LogWarning(
                    exception,
                    "Skipped assembly '{AssemblyPath}' of plugin package '{PackageId}' because it is not a managed assembly.",
                    assemblyPath,
                    packageId);
            }
        }

        return assemblies;
    }

    private static IReadOnlyList<IAgentWorkspacePlugin> Discover(CompositionContainer container)
    {
        var plugins = new List<IAgentWorkspacePlugin>();

        Add(container.GetExports<IAgentWorkspacePlugin>().Select(export => export.Value));
        Add(container.GetExports<IAgentPlugin>().Select(export => export.Value));
        Add(container.GetExports<IUiPlugin>().Select(export => export.Value));

        return plugins;

        void Add(IEnumerable<IAgentWorkspacePlugin> candidates)
        {
            foreach (var candidate in candidates)
            {
                // A class that exports several contracts is instantiated once per contract; the
                // plugin itself is the type, so keep the first instance only.
                if (plugins.Any(existing => existing.GetType() == candidate.GetType()))
                {
                    continue;
                }

                plugins.Add(candidate);
            }
        }
    }
}

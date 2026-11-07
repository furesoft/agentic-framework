using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reads and writes agent cards on disk. Agent documents use the same schema as the local
/// <c>agents.json</c> store, so an exported card can be edited by hand and dropped back in.
/// </summary>
public sealed class AgentCardService : IAgentCardService
{
    /// <summary>The archive entry holding the agent document.</summary>
    public const string AgentsEntryName = "agents.json";

    /// <summary>The archive entry holding the package manifest.</summary>
    public const string ManifestEntryName = "manifest.json";

    private readonly ILogger<AgentCardService>? _logger;
    private readonly HashSet<string> _knownPlugins;

    /// <summary>
    /// Initializes a new instance of the <see cref="AgentCardService"/> class.
    /// </summary>
    /// <param name="logger">Optional logger.</param>
    public AgentCardService(ILogger<AgentCardService>? logger = null)
    {
        _logger = logger;
        _knownPlugins = new HashSet<string>(BuiltInPlugins.KnownNames, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public void ExportCard(AgentConfig agent, string path)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        EnsureDirectory(path);

        var json = AgentConfigSerializer.Serialize([agent]);
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, path, overwrite: true);

        _logger?.LogInformation("Exported agent card with 1 agent to '{Path}'.", path);
    }

    /// <inheritdoc />
    public void ExportPackage(IReadOnlyList<AgentConfig> agents, string path)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        EnsureDirectory(path);

        var manifest = CreateManifest(agents);
        var temporaryPath = path + ".tmp";

        using (var stream = File.Create(temporaryPath))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            WriteEntry(archive, AgentsEntryName, AgentConfigSerializer.Serialize(agents));
            WriteEntry(archive, ManifestEntryName, JsonSerializer.Serialize(manifest, AgentConfigSerializer.Options));
        }

        File.Move(temporaryPath, path, overwrite: true);

        _logger?.LogInformation(
            "Exported agent package with {Count} agent(s) and {PluginCount} plugin reference(s) to '{Path}'.",
            agents.Count,
            manifest.Plugins.Count,
            path);
    }

    /// <inheritdoc />
    public AgentCardImportResult Import(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var extension = Path.GetExtension(path);

        if (extension.Equals(IAgentCardService.PackageExtension, StringComparison.OrdinalIgnoreCase))
        {
            return ImportPackage(path);
        }

        if (extension.Equals(IAgentCardService.CardExtension, StringComparison.OrdinalIgnoreCase))
        {
            return ImportCard(path);
        }

        throw new NotSupportedException(
            $"Unsupported agent card format '{extension}'. Supported formats are '{IAgentCardService.CardExtension}' and '{IAgentCardService.PackageExtension}'.");
    }

    private AgentCardImportResult ImportCard(string path)
    {
        var agents = ReadAgents(File.ReadAllText(path));
        _logger?.LogInformation("Imported {Count} agent(s) from card '{Path}'.", agents.Count, path);

        return new AgentCardImportResult
        {
            Format = AgentCardFormat.Json,
            Agents = agents,
            UnknownPlugins = CollectUnknownPlugins(agents),
        };
    }

    private AgentCardImportResult ImportPackage(string path)
    {
        using var stream = File.OpenRead(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        var entry = archive.GetEntry(AgentsEntryName) ?? FindFallbackEntry(archive)
            ?? throw new InvalidDataException($"The package does not contain an agent document named '{AgentsEntryName}'.");

        using var reader = new StreamReader(entry.Open());
        var agents = ReadAgents(reader.ReadToEnd());

        _logger?.LogInformation(
            "Imported {Count} agent(s) from package '{Path}' using entry '{Entry}'.",
            agents.Count,
            path,
            entry.FullName);

        return new AgentCardImportResult
        {
            Format = AgentCardFormat.Package,
            Agents = agents,
            UnknownPlugins = CollectUnknownPlugins(agents),
        };
    }

    private static IReadOnlyList<AgentConfig> ReadAgents(string json)
    {
        var agents = AgentConfigSerializer.Deserialize(json);

        if (agents.Count == 0)
        {
            throw new InvalidDataException("The agent card does not contain any agent configuration.");
        }

        return agents;
    }

    private static ZipArchiveEntry? FindFallbackEntry(ZipArchive archive)
        => archive.Entries.FirstOrDefault(static entry =>
            entry.Name.EndsWith(IAgentCardService.CardExtension, StringComparison.OrdinalIgnoreCase) &&
            !entry.Name.Equals(ManifestEntryName, StringComparison.OrdinalIgnoreCase));

    private static void WriteEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);

        using var writer = new StreamWriter(entry.Open());
        writer.Write(content);
    }

    private static AgentCardManifest CreateManifest(IReadOnlyList<AgentConfig> agents)
    {
        var knownPlugins = new HashSet<string>(BuiltInPlugins.KnownNames, StringComparer.OrdinalIgnoreCase);
        var plugins = CollectPluginNames(agents)
            .Select(name => new AgentCardPluginReference
            {
                Name = name,
                IsBuiltIn = knownPlugins.Contains(name),
            })
            .ToList();

        return new AgentCardManifest
        {
            Version = AgentCardManifest.CurrentVersion,
            ExportedAt = DateTimeOffset.UtcNow,
            Source = AgentCardManifest.SourceApplication,
            Plugins = plugins,
        };
    }

    private IReadOnlyList<string> CollectUnknownPlugins(IReadOnlyList<AgentConfig> agents)
        => CollectPluginNames(agents)
            .Where(name => !_knownPlugins.Contains(name))
            .ToList();

    private static IEnumerable<string> CollectPluginNames(IReadOnlyList<AgentConfig> agents)
        => agents
            .SelectMany(static agent => agent.EnabledPlugins)
            .Where(static name => !string.IsNullOrWhiteSpace(name))
            .Select(static name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase);

    private static void EnsureDirectory(string path)
    {
        var directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class AgentCardServiceTests
{
    private static readonly DateTimeOffset FixedTimestamp = new(2024, 5, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ExportCard_WritesSingleAgentDocument()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.json");

        try
        {
            service.ExportCard(CreateAgent("Planner", ["Time"]), path);

            Assert.True(File.Exists(path));

            var agents = AgentConfigSerializer.Deserialize(File.ReadAllText(path));

            Assert.Single(agents);
            Assert.Equal("Planner", agents[0].Name);
            Assert.Equal("Time", string.Join(',', agents[0].EnabledPlugins));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void ExportCard_CreatesMissingDirectory()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "nested", "deeper", "card.json");

        try
        {
            service.ExportCard(CreateAgent("Planner", []), path);

            Assert.True(File.Exists(path));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void ExportCard_OverwritesExistingFile()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.json");

        try
        {
            service.ExportCard(CreateAgent("First", []), path);
            service.ExportCard(CreateAgent("Second", []), path);

            var agents = AgentConfigSerializer.Deserialize(File.ReadAllText(path));

            Assert.Equal("Second", agents[0].Name);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void ExportPackage_WritesAgentDocumentAndManifest()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");

        try
        {
            service.ExportPackage([CreateAgent("Planner", ["Time", "CustomSkill"])], path);

            using var archive = ZipFile.OpenRead(path);

            Assert.NotNull(archive.GetEntry(AgentCardService.AgentsEntryName));

            var manifest = ReadManifest(archive);

            Assert.Equal(AgentCardManifest.CurrentVersion, manifest.Version);
            Assert.Equal(AgentCardManifest.SourceApplication, manifest.Source);
            Assert.Equal("CustomSkill,Time", string.Join(',', manifest.Plugins.Select(static plugin => plugin.Name)));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void ExportPackage_MarksBuiltInPluginsInManifest()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");

        try
        {
            service.ExportPackage([CreateAgent("Planner", ["Time", "CustomSkill"])], path);

            using var archive = ZipFile.OpenRead(path);
            var plugins = ReadManifest(archive).Plugins;

            Assert.True(plugins.Single(static plugin => plugin.Name == "Time").IsBuiltIn);
            Assert.False(plugins.Single(static plugin => plugin.Name == "CustomSkill").IsBuiltIn);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void ExportPackage_CollectsPluginNamesOnce()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");

        try
        {
            service.ExportPackage(
                [
                    CreateAgent("First", ["Time"]),
                    CreateAgent("Second", ["Time", "Http"]),
                ],
                path);

            using var archive = ZipFile.OpenRead(path);
            var plugins = ReadManifest(archive).Plugins;

            Assert.Equal("Http,Time", string.Join(',', plugins.Select(static plugin => plugin.Name)));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ReadsJsonCard()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.json");

        try
        {
            service.ExportCard(CreateAgent("Planner", ["Time"]), path);

            var result = service.Import(path);

            Assert.Equal(AgentCardFormat.Json, result.Format);
            Assert.Equal("Planner", result.Agents[0].Name);
            Assert.Empty(result.UnknownPlugins);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ReadsPackage()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");

        try
        {
            service.ExportPackage(
                [CreateAgent("Planner", ["Time"]), CreateAgent("Writer", ["Http"])],
                path);

            var result = service.Import(path);

            Assert.Equal(AgentCardFormat.Package, result.Format);
            Assert.Equal(2, result.Agents.Count);
            Assert.Equal("Planner,Writer", string.Join(',', result.Agents.Select(static agent => agent.Name)));
            Assert.Empty(result.UnknownPlugins);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ReportsUnknownPlugins()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.json");

        try
        {
            service.ExportCard(CreateAgent("Planner", ["Time", "Ghost", "Other"]), path);

            var result = service.Import(path);

            Assert.Equal("Ghost,Other", string.Join(',', result.UnknownPlugins));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_RoundTripsAllAgentFields()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");
        var agent = CreateAgent("Planner", ["Time"]);
        agent.Description = "Plans things";
        agent.Model = "local-model";
        agent.Temperature = 0.2;
        agent.MaxTokens = 1024;

        try
        {
            service.ExportPackage([agent], path);

            var imported = service.Import(path).Agents[0];

            Assert.Equal(agent.Id, imported.Id);
            Assert.Equal("Plans things", imported.Description);
            Assert.Equal("local-model", imported.Model);
            Assert.Equal(0.2, imported.Temperature);
            Assert.Equal(1024, imported.MaxTokens);
            Assert.Equal(agent.CreatedAt, imported.CreatedAt);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ReadsPackageWithoutManifest()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");

        try
        {
            using (var stream = File.Create(path))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                WriteEntry(archive, AgentCardService.AgentsEntryName, AgentConfigSerializer.Serialize([CreateAgent("Planner", ["Time"])]));
            }

            var result = service.Import(path);

            Assert.Equal(AgentCardFormat.Package, result.Format);
            Assert.Equal("Planner", result.Agents[0].Name);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ThrowsOnUnsupportedExtension()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.xml");

        try
        {
            File.WriteAllText(path, "<agents />");

            Assert.Throws<NotSupportedException>(() => service.Import(path));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ThrowsOnInvalidJson()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.json");

        try
        {
            File.WriteAllText(path, "{ not json");

            Assert.Throws<JsonException>(() => service.Import(path));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ThrowsWhenCardHasNoAgents()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "card.json");

        try
        {
            File.WriteAllText(path, AgentConfigSerializer.Serialize([]));

            Assert.Throws<InvalidDataException>(() => service.Import(path));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Import_ThrowsWhenPackageHasNoAgentDocument()
    {
        var service = new AgentCardService();
        var directory = CreateDirectory();
        var path = Path.Combine(directory, "package.zip");

        try
        {
            using (var stream = File.Create(path))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                WriteEntry(archive, AgentCardService.ManifestEntryName, "{}");
            }

            Assert.Throws<InvalidDataException>(() => service.Import(path));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    private static AgentCardManifest ReadManifest(ZipArchive archive)
    {
        var entry = archive.GetEntry(AgentCardService.ManifestEntryName);

        Assert.NotNull(entry);

        using var reader = new StreamReader(entry.Open());
        var manifest = JsonSerializer.Deserialize<AgentCardManifest>(reader.ReadToEnd(), AgentConfigSerializer.Options);

        Assert.NotNull(manifest);

        return manifest;
    }

    private static void WriteEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name);

        using var writer = new StreamWriter(entry.Open());
        writer.Write(content);
    }

    private static AgentConfig CreateAgent(string name, IReadOnlyList<string> plugins) => new()
    {
        Name = name,
        SystemPrompt = $"You are {name}.",
        Model = "local-model",
        EnabledPlugins = [.. plugins],
        CreatedAt = FixedTimestamp,
        UpdatedAt = FixedTimestamp,
    };

    private static string CreateDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "agentcards-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void DeleteDirectory(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}

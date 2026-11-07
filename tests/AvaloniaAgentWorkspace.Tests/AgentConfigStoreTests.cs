using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class AgentConfigStoreTests
{
    private static readonly DateTimeOffset FixedCreatedAt = new(2031, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private static readonly DateTimeOffset FixedUpdatedAt = new(2031, 2, 3, 4, 5, 6, TimeSpan.Zero);

    [Fact]
    public void Save_WritesVersionedCamelCaseDocument()
    {
        var store = CreateStore(out var directory);

        try
        {
            store.Save([CreateAgent()]);

            var json = File.ReadAllText(store.StorePath);

            Assert.Contains("\"version\": 1", json, StringComparison.Ordinal);
            Assert.Contains("\"agents\"", json, StringComparison.Ordinal);
            Assert.Contains("\"systemPrompt\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"SystemPrompt\"", json, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllFields()
    {
        var store = CreateStore(out var directory);

        try
        {
            store.Save([CreateAgent()]);

            var loaded = Assert.Single(store.Load());

            Assert.Equal("11111111111111111111111111111111", loaded.Id);
            Assert.Equal("Research", loaded.Name);
            Assert.Equal("Studies a topic", loaded.Description);
            Assert.Equal("Answer precisely.", loaded.SystemPrompt);
            Assert.Equal("gpt-oss", loaded.Model);
            Assert.Equal(0.3, loaded.Temperature);
            Assert.Equal(2048, loaded.MaxTokens);
            Assert.Equal("Time,FileIO", string.Join(',', loaded.EnabledPlugins));
            Assert.Equal(FixedCreatedAt, loaded.CreatedAt);
            Assert.Equal(FixedUpdatedAt, loaded.UpdatedAt);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_ReturnsEmptyListWhenDocumentIsMissing()
    {
        var store = CreateStore(out var directory);

        try
        {
            Assert.False(store.StoreExists);
            Assert.Empty(store.Load());
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_ReturnsEmptyListWithoutThrowingWhenDocumentIsCorrupt()
    {
        var store = CreateStore(out var directory);

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.StorePath, "{ this is not json");

            Assert.True(store.StoreExists);
            Assert.Empty(store.Load());
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_RepairsNullMembers()
    {
        var store = CreateStore(out var directory);

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.StorePath, """
                {
                  "version": 1,
                  "agents": [
                    {
                      "id": "",
                      "name": null,
                      "systemPrompt": null,
                      "model": null,
                      "enabledPlugins": null
                    }
                  ]
                }
                """);

            var loaded = Assert.Single(store.Load());

            Assert.False(string.IsNullOrWhiteSpace(loaded.Id));
            Assert.Empty(loaded.Name);
            Assert.Empty(loaded.SystemPrompt);
            Assert.Empty(loaded.Model);
            Assert.Empty(loaded.EnabledPlugins);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_RestoresDefaultTemperatureWhenFieldIsMissing()
    {
        var store = CreateStore(out var directory);

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.StorePath, """
                {
                  "agents": [
                    {
                      "id": "22222222222222222222222222222222",
                      "name": "Minimal",
                      "systemPrompt": "Hi",
                      "model": "local-model"
                    }
                  ]
                }
                """);

            var loaded = Assert.Single(store.Load());

            Assert.Equal(0.7, loaded.Temperature);
            Assert.Null(loaded.MaxTokens);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Save_OmitsNullOptionalMembers()
    {
        var store = CreateStore(out var directory);

        try
        {
            var agent = CreateAgent();
            agent.Description = null;
            agent.MaxTokens = null;

            store.Save([agent]);

            var json = File.ReadAllText(store.StorePath);

            Assert.DoesNotContain("\"description\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"maxTokens\"", json, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Save_CreatesMissingDataDirectory()
    {
        var store = CreateStore(out var directory);
        var nested = Path.Combine(directory, "nested", "deeper");

        try
        {
            var nestedStore = new JsonAgentConfigStore(new FakeSettingsService(nested));

            nestedStore.Save([CreateAgent()]);

            Assert.True(File.Exists(nestedStore.StorePath));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Save_SkipsWriteWhenContentIsUnchanged()
    {
        var store = CreateStore(out var directory);

        try
        {
            store.Save([CreateAgent()]);

            var untouched = new DateTime(2001, 9, 11, 12, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(store.StorePath, untouched);

            store.Save([CreateAgent()]);

            Assert.Equal(untouched, File.GetLastWriteTimeUtc(store.StorePath));
            Assert.False(File.Exists(store.StorePath + ".tmp"));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Serializer_DeserializesDocumentWithoutVersion()
    {
        var agents = AgentConfigSerializer.Deserialize("""{ "agents": [] }""");

        Assert.Empty(agents);
    }

    [Fact]
    public void Serializer_ThrowsOnInvalidJson()
    {
        Assert.Throws<JsonException>(() => AgentConfigSerializer.Deserialize("not json"));
    }

    [Fact]
    public void Save_RaisesAgentsChanged()
    {
        var store = CreateStore(out var directory);

        try
        {
            var raised = 0;
            store.AgentsChanged += (_, _) => raised++;

            store.Save([CreateAgent()]);

            Assert.Equal(1, raised);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Save_DoesNotRaiseAgentsChangedWhenNothingChanged()
    {
        var store = CreateStore(out var directory);

        try
        {
            store.Save([CreateAgent()]);

            var raised = 0;
            store.AgentsChanged += (_, _) => raised++;

            // The store skips an identical write, so listeners are not asked to reload.
            store.Save([CreateAgent()]);

            Assert.Equal(0, raised);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    private static AgentConfig CreateAgent() => new()
    {
        Id = "11111111111111111111111111111111",
        Name = "Research",
        Description = "Studies a topic",
        SystemPrompt = "Answer precisely.",
        Model = "gpt-oss",
        Temperature = 0.3,
        MaxTokens = 2048,
        EnabledPlugins = ["Time", "FileIO"],
        CreatedAt = FixedCreatedAt,
        UpdatedAt = FixedUpdatedAt,
    };

    private static JsonAgentConfigStore CreateStore(out string directory)
    {
        directory = Path.Combine(Path.GetTempPath(), "agentstore-" + Guid.NewGuid().ToString("N"));
        return new JsonAgentConfigStore(new FakeSettingsService(directory));
    }

    private static void DeleteDirectory(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class FakeSettingsService(string dataDirectory) : IAppSettingsService
    {
        public AppSettings Current { get; } = new() { DataDirectory = dataDirectory };

        public string SettingsPath => Path.Combine(dataDirectory, "appsettings.user.json");

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}

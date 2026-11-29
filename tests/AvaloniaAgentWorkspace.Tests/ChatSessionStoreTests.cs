using System;
using System.IO;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class ChatSessionStoreTests
{
    private static readonly DateTimeOffset FixedCreatedAt = new(2032, 5, 6, 7, 8, 9, TimeSpan.Zero);
    private static readonly DateTimeOffset FixedUpdatedAt = new(2032, 6, 7, 8, 9, 10, TimeSpan.Zero);

    [Fact]
    public void Save_WritesVersionedCamelCaseDocument()
    {
        var store = CreateStore(out var directory);

        try
        {
            store.Save(CreateDocument(CreateSession()));

            var json = File.ReadAllText(store.StorePath);

            Assert.Contains("\"version\": 1", json, StringComparison.Ordinal);
            Assert.Contains("\"sessions\"", json, StringComparison.Ordinal);
            Assert.Contains("\"activeSessionId\"", json, StringComparison.Ordinal);
            Assert.Contains("\"modelOverride\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"ActiveSessionId\"", json, StringComparison.Ordinal);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTripsSessionsAndActiveId()
    {
        var store = CreateStore(out var directory);

        try
        {
            var session = CreateSession();
            store.Save(CreateDocument(session));

            var document = store.Load();
            var loaded = Assert.Single(document.Sessions);

            Assert.Equal(session.Id, document.ActiveSessionId);
            Assert.Equal("33333333333333333333333333333333", loaded.Id);
            Assert.Equal("Plan the release", loaded.Title);
            Assert.Equal("44444444444444444444444444444444", loaded.AgentId);
            Assert.Equal("qwen3-8b", loaded.ModelOverride);
            Assert.True(loaded.HasCustomTitle);
            Assert.Equal(FixedCreatedAt, loaded.CreatedAt);
            Assert.Equal(FixedUpdatedAt, loaded.UpdatedAt);

            var message = Assert.Single(loaded.Messages);
            Assert.Equal(ChatRole.User, message.Role);
            Assert.Equal("Wie ist der Stand?", message.Content);
            Assert.Equal("Chris", message.AuthorName);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void SaveAndLoad_KeepsMessageOrderAndToolCalls()
    {
        var store = CreateStore(out var directory);

        try
        {
            var session = CreateSession();
            session.Messages.Add(new ChatMessageModel
            {
                Role = ChatRole.Assistant,
                Content = "Fertig.",
                ToolCalls = [new ToolCallRecord("TimePlugin_Now", "{}", "12:00")],
            });

            store.Save(CreateDocument(session));

            var loaded = Assert.Single(store.Load().Sessions);

            Assert.Equal(2, loaded.Messages.Count);
            Assert.Equal(ChatRole.User, loaded.Messages[0].Role);
            Assert.Equal(ChatRole.Assistant, loaded.Messages[1].Role);

            var toolCall = Assert.Single(loaded.Messages[1].ToolCalls);
            Assert.Equal("TimePlugin_Now", toolCall.FunctionName);
            Assert.Equal("{}", toolCall.Arguments);
            Assert.Equal("12:00", toolCall.Result);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void SaveAndLoad_PreservesSubagentRunOrderNestingAndToolCalls()
    {
        var store = CreateStore(out var directory);

        try
        {
            var parent = new SubagentRunRecord(
                "parent",
                null,
                1,
                "research",
                "Research",
                "Research the release",
                SubagentRunStatus.Succeeded,
                FixedCreatedAt,
                FixedUpdatedAt,
                TimeSpan.FromSeconds(4),
                [new ToolActivity("Files.read_file", """{"path":"README.md"}""", ToolActivityState.Succeeded, "notes", TimeSpan.FromSeconds(1))],
                new ChatTokenUsage(12, 8),
                "Research complete");
            var child = new SubagentRunRecord(
                "child",
                parent.Id,
                2,
                "writer",
                "Writer",
                "Summarize the findings",
                SubagentRunStatus.Cancelled,
                FixedCreatedAt.AddSeconds(1),
                FixedUpdatedAt,
                TimeSpan.FromSeconds(2),
                [],
                null,
                "Cancelled");
            var session = CreateSession();
            session.Messages.Add(new ChatMessageModel
            {
                Role = ChatRole.Assistant,
                Content = "Done",
                SubagentRuns = [parent, child],
            });

            store.Save(CreateDocument(session));

            var loaded = Assert.Single(store.Load().Sessions);
            var runs = Assert.Single(loaded.Messages.Skip(1)).SubagentRuns;

            Assert.NotNull(runs);
            Assert.Equal(["parent", "child"], runs!.Select(run => run.Id));
            Assert.Equal("parent", runs[1].ParentId);
            Assert.Equal(2, runs[1].Depth);
            Assert.Equal("Files.read_file", Assert.Single(runs[0].ToolCalls).FunctionName);
            Assert.Equal(20, runs[0].TokenUsage?.TotalTokens);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_MarksRunningSubagentAsCancelled()
    {
        var store = CreateStore(out var directory);

        try
        {
            var session = CreateSession();
            session.Messages.Add(new ChatMessageModel
            {
                Role = ChatRole.Assistant,
                SubagentRuns =
                [
                    new SubagentRunRecord(
                        "running",
                        null,
                        1,
                        "target",
                        "Target",
                        "Still working",
                        SubagentRunStatus.Running,
                        FixedCreatedAt,
                        null,
                        TimeSpan.FromSeconds(3),
                        [],
                        null,
                        null),
                ],
            });
            store.Save(CreateDocument(session));

            var run = Assert.Single(Assert.Single(store.Load().Sessions).Messages.Skip(1).Single().SubagentRuns!);

            Assert.Equal(SubagentRunStatus.Cancelled, run.Status);
            Assert.NotNull(run.EndedAt);
            Assert.Equal(TimeSpan.FromSeconds(3), run.Duration);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Serializer_LeavesSubagentRunsOmittedForLegacyMessages()
    {
        var json = ChatSessionSerializer.Serialize(CreateDocument(CreateSession()));

        Assert.DoesNotContain("\"subagentRuns\"", json, StringComparison.Ordinal);
        var message = Assert.Single(ChatSessionSerializer.Deserialize(json).Sessions[0].Messages);
        Assert.Null(message.SubagentRuns);
    }

    [Fact]
    public void Load_ReturnsEmptyDocumentWhenFileIsMissing()
    {
        var store = CreateStore(out var directory);

        try
        {
            Assert.False(store.StoreExists);

            var document = store.Load();

            Assert.Empty(document.Sessions);
            Assert.Null(document.ActiveSessionId);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_ReturnsEmptyDocumentWithoutThrowingWhenFileIsCorrupt()
    {
        var store = CreateStore(out var directory);

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.StorePath, "{ this is not json");

            Assert.True(store.StoreExists);
            Assert.Empty(store.Load().Sessions);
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
                  "sessions": [
                    {
                      "id": "",
                      "title": null,
                      "messages": [
                        { "role": 1, "content": null, "toolCalls": null },
                        null
                      ]
                    }
                  ]
                }
                """);

            var loaded = Assert.Single(store.Load().Sessions);

            Assert.False(string.IsNullOrWhiteSpace(loaded.Id));
            Assert.Empty(loaded.Title);
            Assert.Null(loaded.AgentId);
            Assert.Null(loaded.ModelOverride);

            var message = Assert.Single(loaded.Messages);
            Assert.Empty(message.Content);
            Assert.Empty(message.ToolCalls);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Load_ClearsDanglingActiveSessionId()
    {
        var store = CreateStore(out var directory);

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(store.StorePath, """
                {
                  "version": 1,
                  "activeSessionId": "does-not-exist",
                  "sessions": [
                    { "id": "55555555555555555555555555555555", "title": "Alt" }
                  ]
                }
                """);

            var document = store.Load();

            Assert.Single(document.Sessions);
            Assert.Null(document.ActiveSessionId);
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
            var nestedStore = new JsonChatSessionStore(new FakeSettingsService(nested));

            nestedStore.Save(CreateDocument(CreateSession()));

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
            var document = CreateDocument(CreateSession());
            store.Save(document);

            var untouched = new DateTime(2001, 9, 11, 12, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(store.StorePath, untouched);

            store.Save(CreateDocument(document.Sessions[0]));

            Assert.Equal(untouched, File.GetLastWriteTimeUtc(store.StorePath));
            Assert.False(File.Exists(store.StorePath + ".tmp"));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Save_RaisesSessionsChanged()
    {
        var store = CreateStore(out var directory);

        try
        {
            var raised = 0;
            store.SessionsChanged += (_, _) => raised++;

            store.Save(CreateDocument(CreateSession()));

            Assert.Equal(1, raised);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Save_DoesNotRaiseSessionsChangedWhenNothingChanged()
    {
        var store = CreateStore(out var directory);

        try
        {
            var document = CreateDocument(CreateSession());
            store.Save(document);

            var raised = 0;
            store.SessionsChanged += (_, _) => raised++;

            // The store skips an identical write, so listeners are not asked to reload.
            store.Save(CreateDocument(document.Sessions[0]));

            Assert.Equal(0, raised);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Serializer_DeserializesDocumentWithoutVersion()
    {
        var document = ChatSessionSerializer.Deserialize("""{ "sessions": [] }""");

        Assert.Empty(document.Sessions);
        Assert.Equal(ChatSessionDocument.CurrentVersion, document.Version);
    }

    [Fact]
    public void Serializer_ThrowsOnInvalidJson()
    {
        Assert.Throws<JsonException>(() => ChatSessionSerializer.Deserialize("not json"));
    }

    [Fact]
    public void CreateEmpty_CopiesAgentContextAndTimestamps()
    {
        var session = ChatSession.CreateEmpty("66666666666666666666666666666666", "llama-3");

        Assert.False(string.IsNullOrWhiteSpace(session.Id));
        Assert.Equal("66666666666666666666666666666666", session.AgentId);
        Assert.Equal("llama-3", session.ModelOverride);
        Assert.False(session.HasCustomTitle);
        Assert.Empty(session.Title);
        Assert.Empty(session.Messages);
        Assert.Equal(session.CreatedAt, session.UpdatedAt);
    }

    private static ChatSession CreateSession()
    {
        var session = new ChatSession
        {
            Id = "33333333333333333333333333333333",
            Title = "Plan the release",
            AgentId = "44444444444444444444444444444444",
            ModelOverride = "qwen3-8b",
            HasCustomTitle = true,
            CreatedAt = FixedCreatedAt,
            UpdatedAt = FixedUpdatedAt,
        };

        session.Messages.Add(new ChatMessageModel
        {
            Role = ChatRole.User,
            Content = "Wie ist der Stand?",
            AuthorName = "Chris",
            Timestamp = FixedCreatedAt,
        });

        return session;
    }

    private static ChatSessionDocument CreateDocument(ChatSession session) => new()
    {
        ActiveSessionId = session.Id,
        Sessions = [session],
    };

    private static JsonChatSessionStore CreateStore(out string directory)
    {
        directory = Path.Combine(Path.GetTempPath(), "chatsessionstore-" + Guid.NewGuid().ToString("N"));
        return new JsonChatSessionStore(new FakeSettingsService(directory));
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

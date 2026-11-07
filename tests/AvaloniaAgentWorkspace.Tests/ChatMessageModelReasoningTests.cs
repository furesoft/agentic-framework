using System;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The reasoning of a thinking model is stored next to the answer, never inside it. These tests
/// pin the round trip and the compatibility with session files written before the field existed.
/// </summary>
public sealed class ChatMessageModelReasoningTests
{
    [Fact]
    public void Serialize_KeepsReasoningOutOfTheContent()
    {
        var session = new ChatSession
        {
            Title = "Denker",
            Messages =
            [
                new ChatMessageModel
                {
                    Role = ChatRole.Assistant,
                    Content = "Die Antwort.",
                    Reasoning = "Erst das, dann jenes.",
                },
            ],
        };

        var json = ChatSessionSerializer.Serialize(ToDocument(session));

        Assert.Contains("\"content\": \"Die Antwort.\"", json, StringComparison.Ordinal);
        Assert.Contains("\"reasoning\": \"Erst das, dann jenes.\"", json, StringComparison.Ordinal);

        var restored = ChatSessionSerializer.Deserialize(json);
        var message = restored.Sessions[0].Messages[0];

        Assert.Equal("Die Antwort.", message.Content);
        Assert.Equal("Erst das, dann jenes.", message.Reasoning);
    }

    [Fact]
    public void Deserialize_TreatsAMissingReasoningAsNull()
    {
        // A session file written before the field existed.
        const string Json = """
            {
              "version": 1,
              "activeSessionId": "s1",
              "sessions": [
                {
                  "id": "s1",
                  "title": "Alt",
                  "messages": [
                    { "role": 2, "content": "Hallo" }
                  ]
                }
              ]
            }
            """;

        var document = ChatSessionSerializer.Deserialize(Json);
        var message = document.Sessions[0].Messages[0];

        Assert.Equal(ChatRole.Assistant, message.Role);
        Assert.Equal("Hallo", message.Content);
        Assert.Null(message.Reasoning);
    }

    [Fact]
    public void Serialize_OmitsAnAbsentReasoning()
    {
        var session = new ChatSession
        {
            Title = "Ohne",
            Messages =
            [
                new ChatMessageModel { Role = ChatRole.User, Content = "Frage" },
            ],
        };

        var json = ChatSessionSerializer.Serialize(ToDocument(session));

        Assert.DoesNotContain("\"reasoning\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_WritesTheReasoningAsCamelCaseMember()
    {
        var message = new ChatMessageModel
        {
            Role = ChatRole.Assistant,
            Content = "Antwort",
            Reasoning = "Gedanke",
        };

        var json = JsonSerializer.Serialize(message, ChatSessionSerializer.Options);

        Assert.Contains("\"reasoning\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Reasoning\"", json, StringComparison.Ordinal);
    }

    private static ChatSessionDocument ToDocument(ChatSession session)
    {
        var document = new ChatSessionDocument { ActiveSessionId = session.Id };
        document.Sessions.Add(session);
        return document;
    }
}

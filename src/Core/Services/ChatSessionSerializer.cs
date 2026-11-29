using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Converts chat sessions to and from JSON. The agent store uses the same option set, so both
/// documents in the data directory share one formatting and naming convention.
/// </summary>
public static class ChatSessionSerializer
{
    /// <summary>Serializer options used for all chat session documents.</summary>
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Serializes the given document.</summary>
    /// <param name="document">Document to serialize.</param>
    /// <returns>The pretty-printed JSON document.</returns>
    public static string Serialize(ChatSessionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return JsonSerializer.Serialize(document, Options);
    }

    /// <summary>Reads a versioned document and repairs missing or null members.</summary>
    /// <param name="json">JSON document previously produced by <see cref="Serialize"/>.</param>
    /// <returns>The stored document; an empty one when the text holds no sessions.</returns>
    /// <exception cref="JsonException">The text is not a valid session document.</exception>
    public static ChatSessionDocument Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        var document = JsonSerializer.Deserialize<ChatSessionDocument>(json, Options);
        if (document?.Sessions is null)
        {
            return new ChatSessionDocument();
        }

        document.Sessions = [.. document.Sessions
            .Where(static session => session is not null)
            .Select(Normalize)];

        // A dangling active identifier would leave the chat page without a session on startup.
        if (document.ActiveSessionId is not null
            && !document.Sessions.Any(session => string.Equals(session.Id, document.ActiveSessionId, StringComparison.Ordinal)))
        {
            document.ActiveSessionId = null;
        }

        return document;
    }

    /// <summary>
    /// Replaces the members the deserializer may have set to <see langword="null"/>, so the rest of
    /// the application can rely on the non-nullable contract of <see cref="ChatSession"/>.
    /// </summary>
    private static ChatSession Normalize(ChatSession session)
    {
        if (string.IsNullOrWhiteSpace(session.Id))
        {
            session.Id = Guid.NewGuid().ToString("N");
        }

        session.Title ??= string.Empty;
        session.Messages ??= [];

        foreach (var message in session.Messages)
        {
            if (message is null)
            {
                continue;
            }

            message.Content ??= string.Empty;
            message.ToolCalls ??= [];

            if (message.SubagentRuns is { } runs)
            {
                for (var index = 0; index < runs.Count; index++)
                {
                    var run = runs[index];
                    if (run.Status == SubagentRunStatus.Running)
                    {
                        runs[index] = run with
                        {
                            Status = SubagentRunStatus.Cancelled,
                            EndedAt = run.EndedAt ?? DateTimeOffset.UtcNow,
                        };
                    }

                    if (runs[index].ToolCalls is null)
                    {
                        runs[index] = runs[index] with { ToolCalls = [] };
                    }
                }
            }
        }

        // Drop entries the deserializer produced as null; downstream code assumes a complete list.
        session.Messages.RemoveAll(static message => message is null);
        return session;
    }
}

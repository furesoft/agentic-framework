using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Converts agent configurations to and from JSON. Every consumer (the local store and,
/// later, agent card import/export) shares <see cref="Options"/> so the files stay compatible.
/// </summary>
public static class AgentConfigSerializer
{
    /// <summary>Serializer options used for all agent JSON documents.</summary>
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Serializes the given agents into a versioned document.</summary>
    /// <param name="agents">Agent configurations to serialize.</param>
    /// <returns>The pretty-printed JSON document.</returns>
    public static string Serialize(IReadOnlyList<AgentConfig> agents)
    {
        ArgumentNullException.ThrowIfNull(agents);

        var document = new AgentConfigDocument { Agents = [.. agents] };
        return JsonSerializer.Serialize(document, Options);
    }

    /// <summary>Reads a versioned document and repairs missing or null members.</summary>
    /// <param name="json">JSON document previously produced by <see cref="Serialize"/>.</param>
    /// <returns>The stored agents, or an empty list when the document holds none.</returns>
    /// <exception cref="JsonException">The text is not a valid agent document.</exception>
    public static IReadOnlyList<AgentConfig> Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        var document = JsonSerializer.Deserialize<AgentConfigDocument>(json, Options);
        if (document?.Agents is null)
        {
            return [];
        }

        return [.. document.Agents
            .Where(static agent => agent is not null)
            .Select(Normalize)];
    }

    /// <summary>
    /// Replaces the members the deserializer may have set to <see langword="null"/>, so the
    /// rest of the application can rely on the non-nullable contract of <see cref="AgentConfig"/>.
    /// </summary>
    private static AgentConfig Normalize(AgentConfig config)
    {
        if (string.IsNullOrWhiteSpace(config.Id))
        {
            config.Id = Guid.NewGuid().ToString("N");
        }

        config.Name ??= string.Empty;
        config.SystemPrompt ??= string.Empty;
        config.Model ??= string.Empty;
        config.EnabledPlugins ??= [];
        return config;
    }
}

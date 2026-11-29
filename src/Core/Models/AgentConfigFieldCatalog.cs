using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

public sealed record AgentConfigField(
    string Key,
    string JsonName,
    bool IsEditable,
    Func<AgentConfig, string?> GetValue,
    Action<AgentConfig, string> SetValue);

public sealed class AgentConfigFieldCatalog
{
    private readonly Dictionary<string, AgentConfigField> _fields;

    public AgentConfigFieldCatalog()
    {
        var fields = new List<AgentConfigField>
        {
            new("name", "name", true, static agent => agent.Name, static (agent, value) => agent.Name = value),
            new("description", "description", true, static agent => agent.Description, static (agent, value) => agent.Description = string.IsNullOrWhiteSpace(value) ? null : value),
            new("systemPrompt", "systemPrompt", true, static agent => agent.SystemPrompt, static (agent, value) => agent.SystemPrompt = value),
            new("model", "model", true, static agent => agent.Model, static (agent, value) => agent.Model = value),
            new("temperature", "temperature", true, static agent => agent.Temperature.ToString(System.Globalization.CultureInfo.InvariantCulture), static (agent, value) =>
            {
                if (double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var temperature))
                    agent.Temperature = temperature;
            }),
            new("maxTokens", "maxTokens", true, static agent => agent.MaxTokens?.ToString(System.Globalization.CultureInfo.InvariantCulture), static (agent, value) =>
            {
                agent.MaxTokens = int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var tokens) ? tokens : null;
            }),
            new("reasoningEffort", "reasoningEffort", true, static agent => agent.ReasoningEffort.ToString(), static (agent, value) =>
            {
                if (Enum.TryParse<ReasoningEffortLevel>(value, true, out var level))
                    agent.ReasoningEffort = level;
            }),
            new("enabledPlugins", "enabledPlugins", true, static agent => string.Join(',', agent.EnabledPlugins), static (agent, value) =>
                agent.EnabledPlugins = [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase)]),
            new("allowedSubagentIds", "allowedSubagentIds", true, static agent => string.Join(',', agent.AllowedSubagentIds), static (agent, value) =>
                agent.AllowedSubagentIds = [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase)]),
            new("maxSubagentDepth", "maxSubagentDepth", true, static agent => agent.MaxSubagentDepth.ToString(CultureInfo.InvariantCulture), static (agent, value) =>
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var depth))
                    agent.MaxSubagentDepth = depth;
            }),
            new("maxSubagentsPerAnswer", "maxSubagentsPerAnswer", true, static agent => agent.MaxSubagentsPerAnswer.ToString(CultureInfo.InvariantCulture), static (agent, value) =>
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var budget))
                    agent.MaxSubagentsPerAnswer = budget;
            }),
            new("subagentTimeoutSeconds", "subagentTimeoutSeconds", true, static agent => agent.SubagentTimeoutSeconds.ToString(CultureInfo.InvariantCulture), static (agent, value) =>
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var timeout))
                    agent.SubagentTimeoutSeconds = timeout;
            }),
        };

        _fields = fields.ToDictionary(static field => field.Key, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<AgentConfigField> Fields => _fields.Values.ToArray();

    public void Register(AgentConfigField field)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field.Key);
        _fields[field.Key] = field;
    }

    public bool TryGet(string key, out AgentConfigField? field)
        => _fields.TryGetValue(key, out field);
}

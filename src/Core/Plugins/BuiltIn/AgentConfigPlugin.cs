using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

public sealed class AgentConfigPlugin
{
    public const string PluginName = "AgentConfig";

    private readonly IAgentConfigStore _store;
    private readonly IAgentSelfConfigContext _context;
    private readonly IAgentSelfConfigDialogService _dialog;
    private readonly IAgentConfigChangeLog _changeLog;
    private readonly ILocalizationService _localization;
    private readonly AgentConfigFieldCatalog _catalog;
    private readonly Func<IReadOnlyList<string>> _knownPlugins;

    public AgentConfigPlugin(
        IAgentConfigStore store,
        IAgentSelfConfigContext context,
        IAgentSelfConfigDialogService dialog,
        IAgentConfigChangeLog changeLog,
        ILocalizationService localization,
        AgentConfigFieldCatalog catalog,
        Func<IReadOnlyList<string>> knownPlugins)
    {
        _store = store;
        _context = context;
        _dialog = dialog;
        _changeLog = changeLog;
        _localization = localization;
        _catalog = catalog;
        _knownPlugins = knownPlugins;
    }

    [KernelFunction("get_configuration")]
    [Description("Returns the editable configuration of the agent currently selected in the chat.")]
    public string GetConfiguration()
    {
        var agent = _context.CurrentAgent;
        if (agent is null)
            return _localization["AgentConfig.NoSelectedAgent"];

        var values = new Dictionary<string, object?>();
        foreach (var field in _catalog.Fields.Where(static field => field.IsEditable))
            values[field.JsonName] = field.GetValue(agent);

        return JsonSerializer.Serialize(values);
    }

    [KernelFunction("propose_change")]
    [Description("Validates and proposes one changed field of the currently selected agent. Call apply_change to request and persist the confirmed change.")]
    public string ProposeChange(
        [Description("Field name returned by get_configuration.")] string field,
        [Description("New field value.")] string value)
    {
        var agent = _context.CurrentAgent;
        if (agent is null)
            return _localization["AgentConfig.NoSelectedAgent"];
        if (!_catalog.TryGet(field, out var descriptor) || descriptor is null)
            return _localization.Get("AgentConfig.UnknownField", field);

        var validation = ValidateAndCreateChange(descriptor, value);
        if (!validation.Valid)
            return validation.Error;

        return JsonSerializer.Serialize(new Dictionary<string, string?>
        {
            [descriptor.JsonName] = validation.NormalizedValue,
        });
    }

    [KernelFunction("apply_change")]
    [Description("Shows a confirmation dialog for changed fields and persists them only after the user approves.")]
    public async Task<string> ApplyChangeAsync(
        [Description("JSON object containing one or more field names and their new values.")] string changesJson,
        CancellationToken cancellationToken = default)
    {
        var agent = _context.CurrentAgent;
        if (agent is null)
            return _localization["AgentConfig.NoSelectedAgent"];

        Dictionary<string, string?> changes;
        try
        {
            changes = JsonSerializer.Deserialize<Dictionary<string, string?>>(
                changesJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
        }
        catch (JsonException)
        {
            return _localization["AgentConfig.InvalidJson"];
        }

        if (changes.Count == 0)
            return _localization["AgentConfig.EmptyProposal"];

        var updated = Clone(agent);
        var fieldChanges = new List<AgentConfigFieldChange>();

        foreach (var (key, rawValue) in changes)
        {
            if (!_catalog.TryGet(key, out var descriptor) || descriptor is null)
            {
                AddRecord("apply_change", key, null, null, AgentConfigChangeDecision.Invalid);
                return _localization.Get("AgentConfig.UnknownField", key);
            }

            var value = rawValue ?? string.Empty;
            var validation = ValidateAndCreateChange(descriptor, value);
            if (!validation.Valid)
            {
                AddRecord("apply_change", descriptor.JsonName, descriptor.GetValue(agent), value, AgentConfigChangeDecision.Invalid);
                return validation.Error;
            }

            descriptor.SetValue(updated, validation.NormalizedValue);
            fieldChanges.Add(new AgentConfigFieldChange(
                descriptor.JsonName,
                descriptor.JsonName,
                descriptor.GetValue(agent),
                validation.NormalizedValue));
        }

        var selection = await _dialog.ShowAsync(new AgentConfigChangeRequest
        {
            AgentName = agent.Name,
            Changes = fieldChanges,
        }, cancellationToken).ConfigureAwait(false);

        if (!selection.Approved)
        {
            foreach (var change in fieldChanges)
                AddRecord("apply_change", change.Field, change.OldValue, change.NewValue, AgentConfigChangeDecision.Rejected);
            return _localization["AgentConfig.Rejected"];
        }

        var agents = _store.Load();
        var persisted = agents.ToArray();
        var index = Array.FindIndex(
            persisted,
            existing => string.Equals(existing.Id, agent.Id, StringComparison.Ordinal));
        if (index < 0)
            return _localization["AgentConfig.NoSelectedAgent"];

        updated.Id = agent.Id;
        updated.CreatedAt = agent.CreatedAt;
        updated.UpdatedAt = DateTimeOffset.UtcNow;
        persisted[index] = updated;
        _store.Save(persisted);

        foreach (var change in fieldChanges)
            AddRecord("apply_change", change.Field, change.OldValue, change.NewValue, AgentConfigChangeDecision.Applied);

        return _localization["AgentConfig.Applied"];
    }

    private (bool Valid, string NormalizedValue, string Error) ValidateAndCreateChange(
        AgentConfigField descriptor,
        string value)
    {
        var normalized = value?.Trim() ?? string.Empty;

        if (descriptor.JsonName == "name")
        {
            if (string.IsNullOrWhiteSpace(normalized))
                return (false, normalized, _localization["AgentConfig.InvalidName"]);
        }
        else if (descriptor.JsonName == "model")
        {
            if (string.IsNullOrWhiteSpace(normalized))
                return (false, normalized, _localization["AgentConfig.InvalidModel"]);
        }
        else if (descriptor.JsonName == "temperature")
        {
            if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var temperature)
                || temperature < 0
                || temperature > 2)
                return (false, normalized, _localization["AgentConfig.InvalidTemperature"]);
            normalized = temperature.ToString(CultureInfo.InvariantCulture);
        }
        else if (descriptor.JsonName == "maxTokens")
        {
            if (!int.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out var tokens)
                || tokens <= 0)
                return (false, normalized, _localization["AgentConfig.InvalidMaxTokens"]);
            normalized = tokens.ToString(CultureInfo.InvariantCulture);
        }
        else if (descriptor.JsonName == "reasoningEffort")
        {
            if (!Enum.TryParse<ReasoningEffortLevel>(normalized, true, out var level)
                || !Enum.IsDefined(level))
                return (false, normalized, _localization["AgentConfig.InvalidReasoningEffort"]);
            normalized = level.ToString();
        }
        else if (descriptor.JsonName == "enabledPlugins")
        {
            var names = normalized
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var known = new HashSet<string>(_knownPlugins(), StringComparer.OrdinalIgnoreCase);
            var unknown = names.Where(name => !known.Contains(name)).ToArray();
            if (unknown.Length > 0)
                return (false, normalized, _localization.Get("AgentConfig.UnknownPlugins", string.Join(", ", unknown)));
            normalized = string.Join(',', names);
        }

        return (true, normalized, string.Empty);
    }

    private void AddRecord(
        string toolName,
        string field,
        string? oldValue,
        string? newValue,
        AgentConfigChangeDecision decision)
        => _changeLog.Add(new AgentConfigChangeRecord(
            _context.SessionId ?? "unknown",
            toolName,
            field,
            oldValue,
            newValue,
            decision));

    private static AgentConfig Clone(AgentConfig source) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Description = source.Description,
        SystemPrompt = source.SystemPrompt,
        Model = source.Model,
        Temperature = source.Temperature,
        MaxTokens = source.MaxTokens,
        ReasoningEffort = source.ReasoningEffort,
        EnabledPlugins = [.. source.EnabledPlugins],
        CreatedAt = source.CreatedAt,
    };
}

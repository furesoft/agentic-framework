using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// Stores workflow definitions as <c>workflows.json</c> in the configured data directory. The file
/// is written through a temporary document so a crash cannot truncate it.
/// </summary>
public sealed class JsonWorkflowStore : IWorkflowStore
{
    /// <summary>Name of the JSON document inside the data directory.</summary>
    public const string FileName = "workflows.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IAppSettingsService _settings;
    private readonly ILogger<JsonWorkflowStore>? _logger;
    private string? _lastSavedJson;

    /// <summary>Creates the store.</summary>
    /// <param name="settings">Settings service that supplies the data directory.</param>
    /// <param name="logger">Optional logger.</param>
    public JsonWorkflowStore(IAppSettingsService settings, ILogger<JsonWorkflowStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? WorkflowsChanged;

    /// <inheritdoc />
    public string StorePath => Path.Combine(
        AppSettingsPaths.ResolveDataDirectory(_settings.Current),
        FileName);

    /// <inheritdoc />
    public bool StoreExists => File.Exists(StorePath);

    /// <inheritdoc />
    public IReadOnlyList<WorkflowDefinition> Load()
    {
        var path = StorePath;

        try
        {
            if (!File.Exists(path))
            {
                _lastSavedJson = null;
                return [];
            }

            var json = File.ReadAllText(path);
            var document = JsonSerializer.Deserialize<WorkflowDocument>(json, SerializerOptions);

            _lastSavedJson = json;

            var workflows = new List<WorkflowDefinition>();
            foreach (var workflow in document?.Workflows ?? [])
            {
                if (workflow is null)
                {
                    continue;
                }

                workflow.Steps ??= [];
                workflow.Name ??= string.Empty;
                workflows.Add(workflow);
            }

            return workflows;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Could not read workflows from {Path}.", path);
            _lastSavedJson = null;
            return [];
        }
    }

    /// <inheritdoc />
    public void Save(IReadOnlyList<WorkflowDefinition> workflows)
    {
        ArgumentNullException.ThrowIfNull(workflows);

        var path = StorePath;
        var json = JsonSerializer.Serialize(
            new WorkflowDocument { Workflows = [.. workflows] },
            SerializerOptions);

        if (json == _lastSavedJson && File.Exists(path))
        {
            return;
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = path + ".tmp";
        File.WriteAllText(temporary, json);
        File.Move(temporary, path, overwrite: true);

        _lastSavedJson = json;
        _logger?.LogInformation("Saved {Count} workflow(s) to {Path}.", workflows.Count, path);

        WorkflowsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Versioned envelope of the document.</summary>
    private sealed class WorkflowDocument
    {
        /// <summary>Gets or sets the format version.</summary>
        public int Version { get; set; } = 1;

        /// <summary>Gets or sets the stored workflows.</summary>
        public List<WorkflowDefinition> Workflows { get; set; } = [];
    }
}
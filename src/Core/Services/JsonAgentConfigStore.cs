using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Stores agent configurations as <c>agents.json</c> in the configured data directory,
/// which defaults to <c>%APPDATA%\AvaloniaAgentWorkspace</c>.
/// </summary>
public sealed class JsonAgentConfigStore : IAgentConfigStore
{
    /// <summary>Name of the JSON document inside the data directory.</summary>
    public const string FileName = "agents.json";

    private readonly IAppSettingsService _settings;
    private readonly ILogger<JsonAgentConfigStore>? _logger;
    private string? _lastSavedJson;

    /// <summary>Initializes a new instance of the <see cref="JsonAgentConfigStore"/> class.</summary>
    /// <param name="settings">Settings service that supplies the data directory.</param>
    /// <param name="logger">Optional logger.</param>
    public JsonAgentConfigStore(IAppSettingsService settings, ILogger<JsonAgentConfigStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? AgentsChanged;

    /// <inheritdoc />
    public string StorePath => Path.Combine(ResolveDirectory(), FileName);

    /// <inheritdoc />
    public bool StoreExists => File.Exists(StorePath);

    /// <inheritdoc />
    public IReadOnlyList<AgentConfig> Load()
    {
        var path = StorePath;

        try
        {
            if (!File.Exists(path))
            {
                _lastSavedJson = null;
                return [];
            }

            var agents = AgentConfigSerializer.Deserialize(File.ReadAllText(path));

            // Remember the canonical form, so the next save of the same data is skipped.
            _lastSavedJson = AgentConfigSerializer.Serialize(agents);
            return agents;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Could not read agent configurations from {Path}.", path);
            _lastSavedJson = null;
            return [];
        }
    }

    /// <inheritdoc />
    public void Save(IReadOnlyList<AgentConfig> agents)
    {
        ArgumentNullException.ThrowIfNull(agents);

        var path = StorePath;
        var json = AgentConfigSerializer.Serialize(agents);

        if (json == _lastSavedJson && File.Exists(path))
        {
            return;
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write next to the target and move afterwards, so a crash cannot truncate an existing file.
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, path, overwrite: true);

        _lastSavedJson = json;
        _logger?.LogInformation("Saved {Count} agent configuration(s) to {Path}.", agents.Count, path);

        AgentsChanged?.Invoke(this, EventArgs.Empty);
    }

    private string ResolveDirectory()
    {
        var configured = _settings.Current.DataDirectory;
        return string.IsNullOrWhiteSpace(configured)
            ? AppSettingsService.DefaultDataDirectory
            : configured;
    }
}

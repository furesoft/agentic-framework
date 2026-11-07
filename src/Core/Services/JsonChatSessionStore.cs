using System;
using System.IO;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Stores the chat sessions as <c>chat-sessions.json</c> in the configured data directory, which
/// defaults to <c>%APPDATA%\AvaloniaAgentWorkspace</c>. The file sits next to <c>agents.json</c>
/// and follows the same conventions.
/// </summary>
public sealed class JsonChatSessionStore : IChatSessionStore
{
    /// <summary>Name of the JSON document inside the data directory.</summary>
    public const string FileName = "chat-sessions.json";

    private readonly IAppSettingsService _settings;
    private readonly ILogger<JsonChatSessionStore>? _logger;
    private string? _lastSavedJson;

    /// <summary>Initializes a new instance of the <see cref="JsonChatSessionStore"/> class.</summary>
    /// <param name="settings">Settings service that supplies the data directory.</param>
    /// <param name="logger">Optional logger.</param>
    public JsonChatSessionStore(IAppSettingsService settings, ILogger<JsonChatSessionStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? SessionsChanged;

    /// <inheritdoc />
    public string StorePath => Path.Combine(ResolveDirectory(), FileName);

    /// <inheritdoc />
    public bool StoreExists => File.Exists(StorePath);

    /// <inheritdoc />
    public ChatSessionDocument Load()
    {
        var path = StorePath;

        try
        {
            if (!File.Exists(path))
            {
                _lastSavedJson = null;
                return new ChatSessionDocument();
            }

            var document = ChatSessionSerializer.Deserialize(File.ReadAllText(path));

            // Remember the canonical form, so the next save of the same data is skipped.
            _lastSavedJson = ChatSessionSerializer.Serialize(document);
            return document;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Could not read chat sessions from {Path}.", path);
            _lastSavedJson = null;
            return new ChatSessionDocument();
        }
    }

    /// <inheritdoc />
    public void Save(ChatSessionDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var path = StorePath;
        var json = ChatSessionSerializer.Serialize(document);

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
        _logger?.LogInformation("Saved {Count} chat session(s) to {Path}.", document.Sessions.Count, path);

        SessionsChanged?.Invoke(this, EventArgs.Empty);
    }

    private string ResolveDirectory()
        => AppSettingsPaths.ResolveDataDirectory(_settings.Current);
}

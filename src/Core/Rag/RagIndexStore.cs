using System;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Persists the knowledge index as a single JSON document next to the other application data.
/// Writes go through a temporary file so a crash during save never leaves a truncated index behind.
/// </summary>
public sealed class RagIndexStore
{
    /// <summary>File name inside the data directory.</summary>
    public const string FileName = "rag-index.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly Func<string> _directoryProvider;
    private readonly ILogger<RagIndexStore>? _logger;
    private readonly object _sync = new();
    private RagIndex? _index;

    /// <summary>Creates a store.</summary>
    /// <param name="directoryProvider">Resolves the data directory on every access.</param>
    /// <param name="logger">Optional logger.</param>
    public RagIndexStore(Func<string> directoryProvider, ILogger<RagIndexStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(directoryProvider);

        _directoryProvider = directoryProvider;
        _logger = logger;
    }

    /// <summary>Gets the full path of the index file.</summary>
    public string StorePath => Path.Combine(_directoryProvider(), FileName);

    /// <summary>Gets a value indicating whether an index file already exists.</summary>
    public bool Exists => File.Exists(StorePath);

    /// <summary>Loads the index, or an empty one when no usable file exists.</summary>
    /// <returns>The current index instance.</returns>
    public RagIndex Load()
    {
        lock (_sync)
        {
            return _index ??= ReadFromDisk();
        }
    }

    /// <summary>Replaces the index and writes it to disk.</summary>
    /// <param name="index">Index to persist.</param>
    public void Save(RagIndex index)
    {
        ArgumentNullException.ThrowIfNull(index);

        lock (_sync)
        {
            _index = index;

            var path = StorePath;
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(index, SerializerOptions);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, json);
            File.Move(temporary, path, overwrite: true);
        }
    }

    /// <summary>Drops the cached instance so the next access reads the file again.</summary>
    public void Invalidate()
    {
        lock (_sync)
        {
            _index = null;
        }
    }

    private RagIndex ReadFromDisk()
    {
        var path = StorePath;

        try
        {
            if (!File.Exists(path))
            {
                return new RagIndex();
            }

            var json = File.ReadAllText(path);
            var index = JsonSerializer.Deserialize<RagIndex>(json, SerializerOptions);

            if (index is null || index.Version != RagIndex.CurrentVersion)
            {
                _logger?.LogWarning(
                    "Knowledge index {Path} has version {Version}; starting with an empty index.",
                    path,
                    index?.Version);
                return new RagIndex();
            }

            index.Documents ??= [];

            return index;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Could not read the knowledge index at {Path}.", path);
            return new RagIndex();
        }
    }
}
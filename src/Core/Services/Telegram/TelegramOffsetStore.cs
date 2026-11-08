using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services.Telegram;

/// <summary>
/// Offset store backed by a small JSON file in the data directory.
/// </summary>
/// <remarks>
/// The file keeps one entry per bot fingerprint instead of a single value, so switching between two
/// tokens does not lose the position of the other one. Write failures are swallowed: a lost offset
/// only costs a repeated message, while an exception here would stop the poller.
/// </remarks>
public sealed class TelegramOffsetStore : ITelegramOffsetStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private readonly string _path;
    private readonly Dictionary<string, long> _offsets;

    /// <summary>Initializes a new instance of the <see cref="TelegramOffsetStore"/> class.</summary>
    /// <param name="path">Full path of the offset file.</param>
    public TelegramOffsetStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _path = path;
        _offsets = Load(path);
    }

    /// <inheritdoc />
    public long Read(string fingerprint)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);

        return _offsets.TryGetValue(fingerprint, out var value) ? value : 0;
    }

    /// <inheritdoc />
    public void Write(string fingerprint, long updateId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fingerprint);

        if (updateId <= 0)
        {
            return;
        }

        if (_offsets.TryGetValue(fingerprint, out var existing) && existing == updateId)
        {
            return;
        }

        _offsets[fingerprint] = updateId;

        try
        {
            var directory = Path.GetDirectoryName(_path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(_path, JsonSerializer.Serialize(_offsets, SerializerOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The in-memory value still works for this run.
        }
    }

    private static Dictionary<string, long> Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return new Dictionary<string, long>(StringComparer.Ordinal);
            }

            var json = File.ReadAllText(path);
            var parsed = JsonSerializer.Deserialize<Dictionary<string, long>>(json, SerializerOptions);

            return parsed is null
                ? new Dictionary<string, long>(StringComparer.Ordinal)
                : new Dictionary<string, long>(parsed, StringComparer.Ordinal);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Dictionary<string, long>(StringComparer.Ordinal);
        }
    }
}

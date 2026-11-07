using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Localization;

/// <summary>
/// Lädt Sprachdateien aus eingebetteten Ressourcen (<c>Localization/Lang/{culture}.json</c>)
/// und optional aus <see cref="LocalizationOptions.OverrideDirectory"/>.
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    private const string ResourcePrefix = "AvaloniaAgentWorkspace.Core.Localization.Lang.";
    private const string ResourceSuffix = ".json";

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly LocalizationOptions _options;
    private readonly Dictionary<string, Dictionary<string, string>> _catalogs =
        new(StringComparer.OrdinalIgnoreCase);

    private Dictionary<string, string> _active = new(StringComparer.Ordinal);
    private Dictionary<string, string> _fallback = new(StringComparer.Ordinal);
    private CultureInfo _currentCulture = CultureInfo.GetCultureInfo("en");

    public LocalizationService(LocalizationOptions? options = null)
    {
        _options = options ?? new LocalizationOptions();
        LoadCatalogs();
        SetCulture(_options.DefaultCulture);
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    private readonly List<WeakReference<EventHandler<CultureChangedEventArgs>>> _cultureHandlers = [];

    /// <summary>
    /// Schwaches Event: verhindert, dass Views/Controls nach dem Entladen im Speicher bleiben,
    /// nur weil sie sich für Sprachwechsel registriert haben.
    /// </summary>
    public event EventHandler<CultureChangedEventArgs>? CultureChanged
    {
        add
        {
            if (value is null)
            {
                return;
            }

            lock (_cultureHandlers)
            {
                _cultureHandlers.RemoveAll(static reference => !reference.TryGetTarget(out _));
                _cultureHandlers.Add(new WeakReference<EventHandler<CultureChangedEventArgs>>(value));
            }
        }

        remove
        {
            if (value is null)
            {
                return;
            }

            lock (_cultureHandlers)
            {
                _cultureHandlers.RemoveAll(reference =>
                    !reference.TryGetTarget(out var target) || target == value);
            }
        }
    }

    private void RaiseCultureChanged()
    {
        EventHandler<CultureChangedEventArgs>[] handlers;
        lock (_cultureHandlers)
        {
            _cultureHandlers.RemoveAll(static reference => !reference.TryGetTarget(out _));
            handlers = _cultureHandlers
                .Select(static reference => reference.TryGetTarget(out var target) ? target : null)
                .Where(static target => target is not null)
                .ToArray()!;
        }

        var args = new CultureChangedEventArgs(_currentCulture);
        foreach (var handler in handlers)
        {
            handler?.Invoke(this, args);
        }
    }

    public string this[string key] => Get(key);

    public CultureInfo CurrentCulture => _currentCulture;

    public IReadOnlyList<CultureInfo> AvailableCultures =>
        _catalogs.Keys
            .Select(static name => CultureInfo.GetCultureInfo(name))
            .OrderBy(static culture => culture.DisplayName, StringComparer.CurrentCulture)
            .ToList();

    public void SetCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        SetCulture(culture.TwoLetterISOLanguageName is { Length: > 0 } code ? code : culture.Name);
    }

    public void SetCulture(string cultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cultureName);

        var match = FindCatalogName(cultureName)
            ?? FindCatalogName(_options.FallbackCulture)
            ?? throw new InvalidOperationException(
                $"No language catalog available. Requested '{cultureName}', fallback '{_options.FallbackCulture}'.");

        _active = _catalogs[match];
        _fallback = FindCatalogName(_options.FallbackCulture) is { } fallbackName
            ? _catalogs[fallbackName]
            : _active;

        _currentCulture = CultureInfo.GetCultureInfo(match);

        CultureInfo.CurrentUICulture = _currentCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _currentCulture;

        // "Item[]" ist der Indexer-Name, auf den Avalonia-Bindings hören.
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(CurrentCulture)));
        RaiseCultureChanged();
    }

    public string Get(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        if (_active.TryGetValue(key, out var value))
        {
            return value;
        }

        return _fallback.TryGetValue(key, out var fallbackValue) ? fallbackValue : key;
    }

    public string Get(string key, params object?[] arguments)
    {
        var template = Get(key);
        return arguments.Length == 0 ? template : string.Format(_currentCulture, template, arguments);
    }

    /// <summary>
    /// Liefert alle Key-Value-Paare einer Sprache (für Tests, CSV-Export und Tools).
    /// </summary>
    public IReadOnlyDictionary<string, string> GetCatalog(string cultureName)
    {
        var match = FindCatalogName(cultureName);
        return match is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(_catalogs[match], StringComparer.Ordinal);
    }

    /// <summary>
    /// Startkultur: gespeicherte Einstellung → Systemsprache → <paramref name="fallback"/>.
    /// </summary>
    public static string ResolveStartupCulture(
        string? preferred,
        IEnumerable<CultureInfo> available,
        CultureInfo? systemCulture = null,
        string fallback = "en")
    {
        var cultures = available.ToList();

        if (!string.IsNullOrWhiteSpace(preferred) && Match(preferred) is { } chosen)
        {
            return chosen;
        }

        var system = systemCulture ?? CultureInfo.CurrentUICulture;
        if (Match(system.Name) is { } systemMatch)
        {
            return systemMatch;
        }

        if (system.TwoLetterISOLanguageName is { Length: > 0 } systemCode && Match(systemCode) is { } codeMatch)
        {
            return codeMatch;
        }

        return cultures.FirstOrDefault(c => string.Equals(c.Name, fallback, StringComparison.OrdinalIgnoreCase))?.Name
            ?? cultures.FirstOrDefault()?.Name
            ?? fallback;

        string? Match(string candidate)
        {
            var exact = cultures.FirstOrDefault(c =>
                string.Equals(c.Name, candidate, StringComparison.OrdinalIgnoreCase));
            if (exact is not null)
            {
                return exact.Name;
            }

            var twoLetter = SafeTwoLetter(candidate);
            if (twoLetter.Length == 0)
            {
                return null;
            }

            return cultures.FirstOrDefault(c =>
                string.Equals(c.TwoLetterISOLanguageName, twoLetter, StringComparison.OrdinalIgnoreCase))?.Name;
        }
    }

    private string? FindCatalogName(string cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return null;
        }

        if (_catalogs.ContainsKey(cultureName))
        {
            return cultureName;
        }

        var twoLetter = SafeTwoLetter(cultureName);
        return _catalogs.Keys.FirstOrDefault(name =>
            string.Equals(name, cultureName, StringComparison.OrdinalIgnoreCase)
            || (twoLetter.Length > 0 && string.Equals(SafeTwoLetter(name), twoLetter, StringComparison.OrdinalIgnoreCase)));
    }

    private static string SafeTwoLetter(string cultureName)
    {
        try
        {
            return CultureInfo.GetCultureInfo(cultureName).TwoLetterISOLanguageName;
        }
        catch (CultureNotFoundException)
        {
            return cultureName.Length >= 2 ? cultureName[..2].ToLowerInvariant() : string.Empty;
        }
    }

    private void LoadCatalogs()
    {
        foreach (var (culture, entries) in ReadEmbeddedCatalogs())
        {
            _catalogs[culture] = entries;
        }

        if (!string.IsNullOrWhiteSpace(_options.OverrideDirectory) && Directory.Exists(_options.OverrideDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(_options.OverrideDirectory!, "*.json"))
            {
                var culture = Path.GetFileNameWithoutExtension(file);
                var entries = ReadFile(file);
                if (_catalogs.TryGetValue(culture, out var existing))
                {
                    foreach (var (key, value) in entries)
                    {
                        existing[key] = value;
                    }
                }
                else
                {
                    _catalogs[culture] = entries;
                }
            }
        }
    }

    private static IEnumerable<(string Culture, Dictionary<string, string> Entries)> ReadEmbeddedCatalogs()
    {
        var assembly = typeof(LocalizationService).GetTypeInfo().Assembly;

        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(ResourcePrefix, StringComparison.Ordinal)
                || !resourceName.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            {
                continue;
            }

            var culture = resourceName[ResourcePrefix.Length..^ResourceSuffix.Length];
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                continue;
            }

            using var reader = new StreamReader(stream);
            yield return (culture, Parse(reader.ReadToEnd()));
        }
    }

    private static Dictionary<string, string> ReadFile(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    private static Dictionary<string, string> Parse(string json)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var document = JsonDocument.Parse(json, JsonOptions);

        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (var property in document.RootElement.EnumerateObject())
        {
            result[property.Name] = property.Value.ValueKind == JsonValueKind.String
                ? property.Value.GetString() ?? string.Empty
                : property.Value.ToString();
        }

        return result;
    }
}

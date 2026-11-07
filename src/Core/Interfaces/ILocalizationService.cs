using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>Argumente eines Kulturwechsels zur Laufzeit.</summary>
public sealed class CultureChangedEventArgs(CultureInfo culture) : EventArgs
{
    public CultureInfo Culture { get; } = culture;
}

/// <summary>
/// Liefert lokalisierte Strings aus JSON-Ressourcen.
/// Die Indexer-Implementierung ist bindbar, damit XAML bei Kulturwechsel automatisch neu bindet.
/// </summary>
public interface ILocalizationService : INotifyPropertyChanged
{
    /// <summary>Lokalisierter Text zum Schlüssel; fehlt der Schlüssel, wird der Schlüssel selbst zurückgegeben.</summary>
    string this[string key] { get; }

    CultureInfo CurrentCulture { get; }

    IReadOnlyList<CultureInfo> AvailableCultures { get; }

    event EventHandler<CultureChangedEventArgs>? CultureChanged;

    /// <summary>Wechselt die Kultur zur Laufzeit (löst <see cref="CultureChanged"/> und Bindungs-Refresh aus).</summary>
    void SetCulture(string cultureName);

    void SetCulture(CultureInfo culture);

    /// <summary>Lokalisierter Text mit <see cref="string.Format(IFormatProvider, string, object?)"/>-Argumenten.</summary>
    string Get(string key, params object?[] arguments);
}

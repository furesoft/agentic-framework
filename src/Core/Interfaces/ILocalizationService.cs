using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>Arguments of a runtime culture change.</summary>
public sealed class CultureChangedEventArgs(CultureInfo culture) : EventArgs
{
    public CultureInfo Culture { get; } = culture;
}

/// <summary>
/// Provides localized strings from JSON resources.
/// The indexer implementation is bindable so XAML rebinds automatically on a culture change.
/// </summary>
public interface ILocalizationService : INotifyPropertyChanged
{
    /// <summary>Localized text for the key; the key itself is returned when it is missing.</summary>
    string this[string key] { get; }

    CultureInfo CurrentCulture { get; }

    IReadOnlyList<CultureInfo> AvailableCultures { get; }

    event EventHandler<CultureChangedEventArgs>? CultureChanged;

    /// <summary>Switches the culture at runtime (raises <see cref="CultureChanged"/> and refreshes bindings).</summary>
    void SetCulture(string cultureName);

    void SetCulture(CultureInfo culture);

    /// <summary>Localized text formatted with <see cref="string.Format(IFormatProvider, string, object?)"/> arguments.</summary>
    string Get(string key, params object?[] arguments);
}

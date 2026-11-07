using System;
using System.ComponentModel;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;

namespace AvaloniaAgentWorkspace.App.Localization;

/// <summary>
/// XAML-Markup-Extension: <c>Text="{loc:Localize Nav.Chat}"</c>.
/// Liefert eine Bindung auf ein <see cref="LocalizedText"/>-Objekt, damit Texte
/// bei einem Sprachwechsel ohne Neustart neu ausgewertet werden.
/// </summary>
public sealed class LocalizeExtension : MarkupExtension
{
    public LocalizeExtension()
    {
    }

    public LocalizeExtension(string key) => Key = key;

    /// <summary>Resource-Key im Schema <c>Area.SubArea.Key</c>.</summary>
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var localization = LocalizationLocator.Current;
        if (localization is null || string.IsNullOrEmpty(Key))
        {
            // Design-Modus oder leere Extension: Key als Text anzeigen.
            return Key;
        }

        var source = new LocalizedText(localization, Key);
        return new Binding(nameof(LocalizedText.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        };
    }
}

/// <summary>
/// Einzelner lokalisierter Text; meldet <c>Value</c> bei Sprachwechsel neu.
/// </summary>
public sealed class LocalizedText : INotifyPropertyChanged
{
    private readonly ILocalizationService _localization;
    private readonly string _key;

    public LocalizedText(ILocalizationService localization, string key)
    {
        _localization = localization;
        _key = key;
        _localization.CultureChanged += OnCultureChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Value => _localization[_key];

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
}

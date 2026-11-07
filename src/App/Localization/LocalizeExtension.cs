using System;
using System.ComponentModel;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;

namespace AvaloniaAgentWorkspace.App.Localization;

/// <summary>
/// XAML markup extension: <c>Text="{loc:Localize Nav.Chat}"</c>.
/// Returns a binding to a <see cref="LocalizedText"/> object so texts are
/// re-evaluated on a culture change without a restart.
/// </summary>
public sealed class LocalizeExtension : MarkupExtension
{
    public LocalizeExtension()
    {
    }

    public LocalizeExtension(string key) => Key = key;

    /// <summary>Resource key in the <c>Area.SubArea.Key</c> scheme.</summary>
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var localization = LocalizationLocator.Current;
        if (localization is null || string.IsNullOrEmpty(Key))
        {
            // Design mode or empty extension: show the key as text.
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
/// A single localized text; re-raises <c>Value</c> on a culture change.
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

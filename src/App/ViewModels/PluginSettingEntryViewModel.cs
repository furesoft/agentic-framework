using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One configuration value of a plugin package: the stored name plus an editable value.
/// </summary>
/// <remarks>
/// The value is written through to <see cref="IPluginSettingsService"/> when the user leaves the
/// field, not on every keystroke, so the settings file is not rewritten while typing. The name is
/// fixed once the entry exists — changing it would silently drop the previous value.
/// </remarks>
public sealed partial class PluginSettingEntryViewModel : ObservableObject
{
    private readonly IPluginSettingsService _settings;
    private readonly string _packageId;

    private string _value;

    /// <summary>Gets the stored name of the value.</summary>
    public string Key { get; }

    /// <summary>Gets or sets the stored value.</summary>
    public string Value
    {
        get => _value;
        set
        {
            if (string.Equals(_value, value, StringComparison.Ordinal))
            {
                return;
            }

            _value = value ?? string.Empty;
            OnPropertyChanged();

            _settings.Set(_packageId, Key, _value);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="PluginSettingEntryViewModel"/> class.</summary>
    /// <param name="settings">Service that owns the persisted values.</param>
    /// <param name="localization">Localization service.</param>
    /// <param name="packageId">NuGet package id the value belongs to.</param>
    /// <param name="key">Stored name of the value.</param>
    /// <param name="value">Stored value.</param>
    public PluginSettingEntryViewModel(
        IPluginSettingsService settings,
        ILocalizationService localization,
        string packageId,
        string key,
        string value)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        _settings = settings;
        _packageId = packageId;
        _value = value ?? string.Empty;

        Key = key;
        RemoveLabel = localization["PluginManager.Settings.Remove"];
    }

    /// <summary>Raised after the value was removed from the package configuration.</summary>
    public event EventHandler? Removed;

    /// <summary>Gets the localized label of the remove button.</summary>
    public string RemoveLabel { get; }

    /// <summary>Removes the value from the package configuration.</summary>
    [RelayCommand]
    private void Remove()
    {
        if (_settings.Remove(_packageId, Key))
        {
            Removed?.Invoke(this, EventArgs.Empty);
        }
    }
}

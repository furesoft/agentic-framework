using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Styling;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Einstellungen: Sprache (Live-Umschaltung), Theme und LLM-Endpunkt.
/// </summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IAppSettingsService _settings;
    private readonly ISemanticKernelService _kernel;

    public SettingsViewModel(
        ILocalizationService localization,
        IAppSettingsService settings,
        ISemanticKernelService kernel)
    {
        _localization = localization;
        _settings = settings;
        _kernel = kernel;

        Cultures = new ObservableCollection<CultureInfo>(_localization.AvailableCultures);
        _selectedCulture = Cultures.FirstOrDefault(c =>
                                string.Equals(c.Name, _localization.CurrentCulture.Name, StringComparison.OrdinalIgnoreCase))
                            ?? Cultures.FirstOrDefault()
                            ?? CultureInfo.CurrentUICulture;

        _theme = _settings.Current.Theme;
        _llmEndpoint = _settings.Current.LlmEndpoint;

        _isSystemTheme = _theme is not ("Light" or "Dark");
        _isLightTheme = _theme == "Light";
        _isDarkTheme = _theme == "Dark";

        _localization.CultureChanged += OnCultureChanged;
    }

    public ObservableCollection<CultureInfo> Cultures { get; }

    [ObservableProperty]
    private CultureInfo _selectedCulture;

    [ObservableProperty]
    private string _theme;

    [ObservableProperty]
    private string _llmEndpoint;

    [ObservableProperty]
    private string? _connectionStatus;

    [ObservableProperty]
    private bool _isSystemTheme;

    [ObservableProperty]
    private bool _isLightTheme;

    [ObservableProperty]
    private bool _isDarkTheme;

    public string Title => _localization["Settings.Title"];

    public string Description => _localization["Settings.Description"];

    public string LanguageLabel => _localization["Settings.Language"];

    public string ThemeLabel => _localization["Settings.Theme"];

    public string EndpointLabel => _localization["Settings.LlmEndpoint"];

    public string TestConnectionLabel => _localization["Settings.TestConnection"];

    partial void OnSelectedCultureChanged(CultureInfo value)
    {
        if (value is null)
        {
            return;
        }

        _localization.SetCulture(value);
        _settings.Current.Language = value.Name;
        _settings.Save();
    }

    partial void OnThemeChanged(string value)
    {
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = value switch
            {
                "Light" => ThemeVariant.Light,
                "Dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }

        IsSystemTheme = value is not ("Light" or "Dark");
        IsLightTheme = value == "Light";
        IsDarkTheme = value == "Dark";

        _settings.Current.Theme = value;
        _settings.Save();
    }

    partial void OnIsSystemThemeChanged(bool value)
    {
        if (value)
        {
            Theme = "System";
        }
    }

    partial void OnIsLightThemeChanged(bool value)
    {
        if (value)
        {
            Theme = "Light";
        }
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        if (value)
        {
            Theme = "Dark";
        }
    }

    partial void OnLlmEndpointChanged(string value)
    {
        _settings.Current.LlmEndpoint = value;
        _settings.Save();
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task TestConnectionAsync()
    {
        ConnectionStatus = _localization["Common.Loading"];
        var ok = await _kernel.TestConnectionAsync().ConfigureAwait(true);
        ConnectionStatus = _localization[ok ? "Settings.ConnectionOk" : "Settings.ConnectionFailed"];
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(ThemeLabel));
        OnPropertyChanged(nameof(EndpointLabel));
        OnPropertyChanged(nameof(TestConnectionLabel));
    }
}

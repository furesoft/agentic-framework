using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.App.Theming;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Core.Updates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Settings: language (live switching), theme, accent color, LLM endpoint and data directory.
/// </summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IAppSettingsService _settings;
    private readonly IModelProviderCatalog _providers;
    private readonly ISemanticKernelService _kernel;
    private readonly IFilePickerService _filePicker;
    private readonly IUpdateService _updates;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    public SettingsViewModel(
        ILocalizationService localization,
        IAppSettingsService settings,
        IModelProviderCatalog providers,
        ISemanticKernelService kernel,
        IFilePickerService filePicker,
        IUpdateService updates)
    {
        _localization = localization;
        _settings = settings;
        _providers = providers;
        _kernel = kernel;
        _filePicker = filePicker;
        _updates = updates;

        Cultures = new ObservableCollection<CultureOption>(
            _localization.AvailableCultures.Select(static culture => new CultureOption(culture)));
        RefreshCultureNames();
        _selectedCulture = Cultures.FirstOrDefault(option =>
                                string.Equals(
                                    option.Culture.Name,
                                    _localization.CurrentCulture.Name,
                                    StringComparison.OrdinalIgnoreCase));

        AccentOptions = new ObservableCollection<AccentOption>(AccentPalette.Create());
        RefreshAccentNames();

        _theme = _settings.Current.Theme;
        _llmEndpoint = _providers.ActiveProfile.Endpoint;
        _dataDirectory = _settings.Current.DataDirectory ?? string.Empty;

        _isSystemTheme = _theme is not ("Light" or "Dark");
        _isLightTheme = _theme == "Light";
        _isDarkTheme = _theme == "Dark";

        _selectedAccent = FindAccent(_settings.Current.AccentColor);

        // The localization service stores culture handlers as weak references, so the
        // delegate needs a strong root here to stay subscribed.
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;
    }

    public ObservableCollection<CultureOption> Cultures { get; }

    public ObservableCollection<AccentOption> AccentOptions { get; }

    [ObservableProperty]
    private CultureOption? _selectedCulture;

    [ObservableProperty]
    private string _theme;

    [ObservableProperty]
    private AccentOption _selectedAccent;

    [ObservableProperty]
    private string _llmEndpoint;

    /// <summary>Configured data directory; empty means the default under <c>%APPDATA%</c>.</summary>
    [ObservableProperty]
    private string _dataDirectory;

    [ObservableProperty]
    private string? _connectionStatus;

    [ObservableProperty]
    private bool _isSystemTheme;

    [ObservableProperty]
    private bool _isLightTheme;

    [ObservableProperty]
    private bool _isDarkTheme;

    /// <summary>Outcome of the last manual update check; empty until one ran.</summary>
    [ObservableProperty]
    private string? _updateStatus;

    [ObservableProperty]
    private bool _hasUpdateStatus;

    [ObservableProperty]
    private bool _isCheckingForUpdates;

    // The status line is kept as key + arguments so a culture change can re-render it.
    private string? _updateStatusKey;
    private object?[] _updateStatusArguments = [];

    public string Title => _localization["Settings.Title"];

    public string Description => _localization["Settings.Description"];

    public string LanguageLabel => _localization["Settings.Language"];

    public string ThemeLabel => _localization["Settings.Theme"];

    public string AccentLabel => _localization["Settings.Accent"];

    public string EndpointLabel => _localization["Settings.LlmEndpoint"];

    public string TestConnectionLabel => _localization["Settings.TestConnection"];

    public string DataDirectoryLabel => _localization["Settings.DataDirectory"];

    public string DataDirectoryHint => _localization["Settings.DataDirectoryHint"];

    public string BrowseLabel => _localization["Settings.Browse"];

    public string ResetLabel => _localization["Settings.Reset"];

    public string UpdatesLabel => _localization["Settings.Updates.Label"];

    public string CheckUpdatesLabel => _localization["Settings.Updates.Check"];

    public string UpdateCurrentVersionLabel => _localization["Settings.Updates.CurrentVersion"];

    /// <summary>The version of the running build, as reported by the installer.</summary>
    public string CurrentVersionText => _updates.CurrentVersion;

    /// <summary>
    /// The folder that is actually used: the configured one, or the default when the field is empty.
    /// </summary>
    public string EffectiveDataDirectory => AppSettingsPaths.ResolveDataDirectory(_settings.Current);

    /// <summary>Runs an update check on demand and reports the outcome in the status line.</summary>
    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        if (IsCheckingForUpdates)
        {
            return;
        }

        IsCheckingForUpdates = true;
        SetUpdateStatus("Settings.Updates.Checking");

        try
        {
            await _updates.RefreshAsync();
            OnPropertyChanged(nameof(CurrentVersionText));
            SetUpdateStatusForResult();
        }
        finally
        {
            IsCheckingForUpdates = false;
        }
    }

    private void SetUpdateStatusForResult()
    {
        var result = _updates.LastResult;

        switch (result.Status)
        {
            case UpdateCheckStatus.UpdateAvailable:
                SetUpdateStatus("Settings.Updates.Available", result.AvailableVersion ?? string.Empty);
                break;
            case UpdateCheckStatus.UpToDate:
                SetUpdateStatus("Settings.Updates.UpToDate");
                break;
            case UpdateCheckStatus.Unsupported:
                SetUpdateStatus("Settings.Updates.Unsupported");
                break;
            case UpdateCheckStatus.Failed:
                SetUpdateStatus("Settings.Updates.Failed", result.Detail ?? string.Empty);
                break;
            default:
                HasUpdateStatus = false;
                UpdateStatus = null;
                _updateStatusKey = null;
                break;
        }
    }

    private void SetUpdateStatus(string key, params object?[] arguments)
    {
        _updateStatusKey = key;
        _updateStatusArguments = arguments;
        UpdateStatus = _localization.Get(key, arguments);
        HasUpdateStatus = true;
    }

    partial void OnSelectedCultureChanged(CultureOption? value)
    {
        if (value is null)
        {
            return;
        }

        _localization.SetCulture(value.Culture);
        _settings.Current.Language = value.Culture.Name;
        _settings.Save();
    }

    partial void OnThemeChanged(string value)
    {
        ThemeApplier.ApplyTheme(value);

        IsSystemTheme = value is not ("Light" or "Dark");
        IsLightTheme = value == "Light";
        IsDarkTheme = value == "Dark";

        _settings.Current.Theme = value;
        _settings.Save();
    }

    partial void OnSelectedAccentChanged(AccentOption value)
    {
        if (value is null)
        {
            return;
        }

        ThemeApplier.ApplyAccent(value.Hex);

        _settings.Current.AccentColor = value.IsSystemAccent ? null : value.Hex;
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
        _providers.ActiveProfile.Endpoint = value;
        _settings.Save();
        _kernel.ResetKernel();
    }

    partial void OnDataDirectoryChanged(string value)
    {
        _settings.Current.DataDirectory = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        _settings.Save();

        OnPropertyChanged(nameof(EffectiveDataDirectory));
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task BrowseDataDirectoryAsync()
    {
        var selected = await _filePicker
            .PickFolderAsync(DataDirectoryLabel, EffectiveDataDirectory)
            .ConfigureAwait(true);

        if (selected is not null)
        {
            DataDirectory = selected;
        }
    }

    /// <summary>Clears the field so the default directory in the user profile is used again.</summary>
    [RelayCommand]
    private void ResetDataDirectory() => DataDirectory = string.Empty;

    [RelayCommand]
    private async System.Threading.Tasks.Task TestConnectionAsync()
    {
        ConnectionStatus = _localization["Common.Loading"];
        var ok = await _kernel.TestConnectionAsync().ConfigureAwait(true);
        ConnectionStatus = _localization[ok ? "Settings.ConnectionOk" : "Settings.ConnectionFailed"];
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        RefreshCultureNames();
        RefreshAccentNames();

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(ThemeLabel));
        OnPropertyChanged(nameof(AccentLabel));
        OnPropertyChanged(nameof(EndpointLabel));
        OnPropertyChanged(nameof(TestConnectionLabel));
        OnPropertyChanged(nameof(DataDirectoryLabel));
        OnPropertyChanged(nameof(DataDirectoryHint));
        OnPropertyChanged(nameof(BrowseLabel));
        OnPropertyChanged(nameof(ResetLabel));
        OnPropertyChanged(nameof(EffectiveDataDirectory));
        OnPropertyChanged(nameof(UpdatesLabel));
        OnPropertyChanged(nameof(CheckUpdatesLabel));
        OnPropertyChanged(nameof(UpdateCurrentVersionLabel));

        // Re-render the status line so it follows the language switch as well.
        if (_updateStatusKey is not null)
        {
            UpdateStatus = _localization.Get(_updateStatusKey, _updateStatusArguments);
        }
    }

    private void RefreshCultureNames()
    {
        foreach (var option in Cultures)
        {
            option.RefreshName(_localization);
        }
    }

    private void RefreshAccentNames()
    {
        foreach (var option in AccentOptions)
        {
            option.Name = _localization[option.LocalizationKey];
        }
    }

    private AccentOption FindAccent(string? accentHex)
    {
        var stored = accentHex ?? string.Empty;

        return AccentOptions.FirstOrDefault(option =>
                   string.Equals(option.Hex, stored, StringComparison.OrdinalIgnoreCase))
               ?? AccentOptions[0];
    }
}

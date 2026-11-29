using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.App.Theming;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Core.Updates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Settings: language (live switching), theme, accent color, the model provider with endpoint,
/// model, API key and connection test, and the data directory.
/// </summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IAppSettingsService _settings;
    private readonly IModelProviderCatalog _providers;
    private readonly IModelCatalogService _catalog;
    private readonly ILocalProviderDiscoveryService _discovery;
    private readonly ILlmConnectionProbe _probe;
    private readonly IFilePickerService _filePicker;
    private readonly IUpdateService _updates;
    private readonly IAutostartService _autostart;
    private readonly ISpeechSynthesisService _speech;
        private readonly IRagService? _rag;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    /// <summary>Set while the view model copies profile values into its own properties.</summary>
    private bool _isApplyingProfile;

    /// <summary>Set while the autostart switches are normalized without touching the registry.</summary>
    private bool _isApplyingAutostart;

    public SettingsViewModel(
        ILocalizationService localization,
        IAppSettingsService settings,
        IModelProviderCatalog providers,
        IModelCatalogService catalog,
        ILocalProviderDiscoveryService discovery,
        ILlmConnectionProbe probe,
        IFilePickerService filePicker,
        IUpdateService updates,
        IAutostartService autostart,
                ISpeechSynthesisService? speech = null,
                IRagService? rag = null)
    {
        _localization = localization;
        _settings = settings;
        _providers = providers;
        _catalog = catalog;
        _discovery = discovery;
        _probe = probe;
        _filePicker = filePicker;
        _updates = updates;
        _autostart = autostart;
        _speech = speech ?? NullSpeechSynthesisService.Instance;
                _rag = rag;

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

        Providers = new ObservableCollection<ProviderOption>(
            _providers.Profiles.Select(static profile => new ProviderOption(profile)));
        RefreshProviderNames();

        // Assigning the backing field keeps the change handlers out of construction; the page
        // starts on the active profile and only an explicit selection switches providers.
        _selectedProvider = Providers.FirstOrDefault(option =>
            string.Equals(option.Profile.Id, _providers.ActiveProfile.Id, StringComparison.Ordinal));

        ApplyProfileToFields(_selectedProvider?.Profile);

        _theme = _settings.Current.Theme;
        _dataDirectory = _settings.Current.DataDirectory ?? string.Empty;
        _globalSystemPrompt = _settings.Current.GlobalSystemPrompt ?? string.Empty;
        _ocrImagesAlways = _settings.Current.OcrImagesAlways;
        _speechRate = SpeechSynthesisOptions.NormalizeRate(_settings.Current.SpeechRate);
        _speechVolume = SpeechSynthesisOptions.NormalizeVolume(_settings.Current.SpeechVolume);
        _autoReadAnswers = _settings.Current.AutoReadAnswers;
                _embeddingModel = _settings.Current.EmbeddingModel ?? string.Empty;
        IsSpeechAvailable = _speech.IsAvailable;

        _isSystemTheme = _theme is not ("Light" or "Dark");
        _isLightTheme = _theme == "Light";
        _isDarkTheme = _theme == "Dark";

        _selectedAccent = FindAccent(_settings.Current.AccentColor);
        RefreshApiKeyStatus();

        // The guard keeps the change handlers out of construction: the stored state is not written
        // back (and the registry is not touched twice) while the page is being built.
        _isApplyingAutostart = true;
        IsAutostartSupported = _autostart.IsSupported;
        StartWithWindows = _settings.Current.StartWithWindows;
        StartMinimized = _settings.Current.StartMinimized;
        _isApplyingAutostart = false;

        SyncAutostartEntry();

        RefreshKnowledgeDocuments();

        // The localization service stores culture handlers as weak references, so the
        // delegate needs a strong root here to stay subscribed.
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        // Runs in the background: the page stays usable while the local endpoints are probed and
        // simply shows no suggestion when none of them is running.
        DiscoverLocalProvidersCommand.Execute(null);

        // Loading the voice list talks to the system, so it never blocks the page.
        _ = LoadSpeechVoicesAsync();
    }

    /// <summary>Gets the voices the configured engine offers; empty when it is unavailable.</summary>
    public ObservableCollection<SpeechVoice> SpeechVoices { get; } = [];

    public ObservableCollection<CultureOption> Cultures { get; }

    public ObservableCollection<AccentOption> AccentOptions { get; }

    /// <summary>Gets the configured model providers, in the order the catalog keeps them.</summary>
    public ObservableCollection<ProviderOption> Providers { get; }

    /// <summary>Gets the models the selected provider reported. Empty until a listing was requested - the
    /// dropdown is a convenience, the model can always be typed by hand.
    /// </summary>
    public ObservableCollection<ModelCatalogEntry> Models { get; } = [];

    /// <summary>
    /// Gets the local providers that answered during the last discovery run. Empty when none of
    /// them is running, which is a normal state and not an error.
    /// </summary>
    public ObservableCollection<LocalProviderOption> DiscoveredProviders { get; } = [];

    [ObservableProperty]
    private CultureOption? _selectedCulture;

    [ObservableProperty]
    private string _theme;

    [ObservableProperty]
    private AccentOption _selectedAccent;

    /// <summary>Gets or sets the provider the endpoint, model and key fields belong to.</summary>
    [ObservableProperty]
    private ProviderOption? _selectedProvider;

    /// <summary>Gets or sets the base address of the selected provider.</summary>
    [ObservableProperty]
    private string _llmEndpoint = string.Empty;

    /// <summary>Gets or sets the model id; empty means the provider's placeholder is used.</summary>
    [ObservableProperty]
    private string _llmModel = string.Empty;

    /// <summary>
    /// Gets or sets the API key of the selected provider. It is held in memory only: the settings
    /// file never stores it, so it has to be entered again after a restart.
    /// </summary>
    [ObservableProperty]
    private string _apiKey = string.Empty;

    /// <summary>Gets or sets the model picked from the provider's listing.</summary>
    [ObservableProperty]
    private ModelCatalogEntry? _selectedModel;

    /// <summary>Configured data directory; empty means the default under <c>%APPDATA%</c>.</summary>
    [ObservableProperty]
    private string _dataDirectory;

    /// <summary>
    /// Instructions that apply to every agent, such as the answer language or the tone.
    /// </summary>
    [ObservableProperty]
    private string _globalSystemPrompt;

    /// <summary>
    /// Whether the text of a sent picture is recognized even when the model reads pictures itself.
    /// </summary>
    [ObservableProperty]
    private bool _ocrImagesAlways;

    /// <summary>Whether the system offers a speech engine; without one the section only explains that.</summary>
    [ObservableProperty]
    private bool _isSpeechAvailable;

    /// <summary>The voice the next answer is read in; <see langword="null"/> keeps the system default.</summary>
    [ObservableProperty]
    private SpeechVoice? _selectedSpeechVoice;

    /// <summary>Speaking rate, normalized to the range the engine accepts.</summary>
    [ObservableProperty]
    private double _speechRate = 1.0;

    /// <summary>Playback volume, between 0 and 1.</summary>
    [ObservableProperty]
    private double _speechVolume = 1.0;

    /// <summary>Whether a finished answer is read out loud without pressing the speaker button.</summary>
    [ObservableProperty]
    private bool _autoReadAnswers;

    /// <summary>Gets or sets the outcome of the last connection test.</summary>
    [ObservableProperty]
    private string? _connectionStatus;

    /// <summary>Gets or sets a value indicating whether a connection status is shown.</summary>
    [ObservableProperty]
    private bool _hasConnectionStatus;

    /// <summary>Gets or sets the outcome of the last model listing request.</summary>
    [ObservableProperty]
    private string? _modelListStatus;

    /// <summary>Gets or sets a value indicating whether a model list status is shown.</summary>
    [ObservableProperty]
    private bool _hasModelListStatus;

    /// <summary>Gets or sets the localized statement about the selected provider's API key.</summary>
    [ObservableProperty]
    private string? _apiKeyStatus;

    /// <summary>Gets or sets a value indicating whether a statement about the API key is shown.</summary>
    [ObservableProperty]
    private bool _hasApiKeyStatus;

    /// <summary>Gets or sets the local provider picked from the discovery dropdown.</summary>
    [ObservableProperty]
    private LocalProviderOption? _selectedDiscoveredProvider;

    /// <summary>Gets or sets a value indicating whether a suggestion can be applied.</summary>
    [ObservableProperty]
    private bool _hasSelectedDiscoveredProvider;

    /// <summary>Gets or sets the outcome of the last discovery run.</summary>
    [ObservableProperty]
    private string? _discoveryStatus;

    /// <summary>Gets or sets a value indicating whether a discovery status is shown.</summary>
    [ObservableProperty]
    private bool _hasDiscoveryStatus;

    /// <summary>Gets or sets a value indicating whether local endpoints are being probed.</summary>
    [ObservableProperty]
    private bool _isDiscoveringProviders;

    /// <summary>Gets or sets a value indicating whether a model listing request is running.</summary>
    [ObservableProperty]
    private bool _isLoadingModels;

    /// <summary>Gets or sets a value indicating whether a connection test is running.</summary>
    [ObservableProperty]
    private bool _isTestingConnection;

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

    /// <summary>Gets a value indicating whether the platform knows an autostart entry.</summary>
    [ObservableProperty]
    private bool _isAutostartSupported;

    /// <summary>Gets or sets a value indicating whether the application starts with Windows.</summary>
    [ObservableProperty]
    private bool _startWithWindows;

    /// <summary>Gets or sets a value indicating whether such a start stays in the notification area.</summary>
    [ObservableProperty]
    private bool _startMinimized;

    /// <summary>Gets or sets the outcome of the last autostart change.</summary>
    [ObservableProperty]
    private string? _autostartStatus;

    /// <summary>Gets or sets a value indicating whether an autostart status is shown.</summary>
    [ObservableProperty]
    private bool _hasAutostartStatus;

    // The status lines are kept as key + arguments so a culture change can re-render them.
    private string? _updateStatusKey;
    private object?[] _updateStatusArguments = [];
    private string? _connectionStatusKey;
    private object?[] _connectionStatusArguments = [];
    private string? _modelListStatusKey;
    private object?[] _modelListStatusArguments = [];
    private string? _apiKeyStatusKey;
    private string? _discoveryStatusKey;
    private object?[] _discoveryStatusArguments = [];
    private string? _autostartStatusKey;
    private object?[] _autostartStatusArguments = [];
        private string? _knowledgeStatusKey;
        private object?[] _knowledgeStatusArguments = [];

    public string Title => _localization["Settings.Title"];

    public string Description => _localization["Settings.Description"];

    public string LanguageLabel => _localization["Settings.Language"];

    public string ThemeLabel => _localization["Settings.Theme"];

    public string AccentLabel => _localization["Settings.Accent"];

    public string ProviderLabel => _localization["Settings.Provider"];

    public string DiscoveryLabel => _localization["Settings.Discovery.Label"];

    public string DiscoveryHint => _localization["Settings.Discovery.Hint"];

    public string DiscoveryPlaceholder => _localization["Settings.Discovery.Placeholder"];

    public string DiscoverLocalLabel => _localization["Settings.Discovery.Search"];

    public string ApplyDiscoveredLabel => _localization["Settings.Discovery.Apply"];

    public string EndpointLabel => _localization["Settings.LlmEndpoint"];

    public string ModelLabel => _localization["Settings.LlmModel"];

    public string ModelHint => _localization["Settings.LlmModelHint"];

    public string ModelsPlaceholder => _localization["Settings.Models.Placeholder"];

    public string LoadModelsLabel => _localization["Settings.Models.Load"];

    public string ApiKeyLabel => _localization["Settings.ApiKey"];

    public string ApiKeyHint => _localization["Settings.ApiKeyHint"];

    public string TestConnectionLabel => _localization["Settings.TestConnection"];

    public string DataDirectoryLabel => _localization["Settings.DataDirectory"];

    public string DataDirectoryHint => _localization["Settings.DataDirectoryHint"];

    public string BrowseLabel => _localization["Settings.Browse"];

    public string ResetLabel => _localization["Settings.Reset"];

    public string UpdatesLabel => _localization["Settings.Updates.Label"];

    public string CheckUpdatesLabel => _localization["Settings.Updates.Check"];

    public string UpdateCurrentVersionLabel => _localization["Settings.Updates.CurrentVersion"];

    /// <summary>Heading of the local knowledge base section.</summary>
    public string KnowledgeLabel => _localization["Settings.Knowledge.Label"];

    /// <summary>Label of the embedding model field.</summary>
    public string EmbeddingModelLabel => _localization["Settings.Knowledge.EmbeddingModel"];

    /// <summary>Explains where the embedding model has to be served.</summary>
    public string EmbeddingModelHint => _localization["Settings.Knowledge.EmbeddingModelHint"];

    /// <summary>Label of the button that indexes a folder.</summary>
    public string AddKnowledgeFolderLabel => _localization["Settings.Knowledge.AddFolder"];

    /// <summary>Label of the button that drops every indexed document.</summary>
    public string ClearKnowledgeLabel => _localization["Settings.Knowledge.Clear"];

        /// <summary>Label of the button that reloads the document list.</summary>
        public string RefreshKnowledgeLabel => _localization["Common.Refresh"];

    /// <summary>Shown when nothing is indexed yet.</summary>
    public string KnowledgeEmptyLabel => _localization["Settings.Knowledge.Empty"];

    /// <summary>Shown when no embedding model is configured.</summary>
    public string KnowledgeUnavailableHint => _localization["Settings.Knowledge.Unavailable"];

    /// <summary>Gets the indexed documents shown in the section.</summary>
    public ObservableCollection<KnowledgeDocumentItem> KnowledgeDocuments { get; } = [];

    /// <summary>Gets a value indicating whether the knowledge base can work at all.</summary>
    public bool IsKnowledgeAvailable => _rag is { IsAvailable: true };

    /// <summary>Gets a value indicating whether the section lists any document.</summary>
    public bool HasKnowledgeDocuments => KnowledgeDocuments.Count > 0;

    /// <summary>Gets a value indicating whether the empty-state text should appear.</summary>
    public bool IsKnowledgeEmpty => KnowledgeDocuments.Count == 0;

    /// <summary>Gets a value indicating whether the last knowledge action reported a result.</summary>
    public bool HasKnowledgeStatus => !string.IsNullOrEmpty(KnowledgeStatus);

    [ObservableProperty]
    private string? _knowledgeStatus;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshKnowledgeCommand))]
    private bool _isIndexingKnowledge;

    [ObservableProperty]
    private string _embeddingModel = string.Empty;

    public string StartupLabel => _localization["Settings.Startup.Label"];

    public string AutostartLabel => _localization["Settings.Startup.Autostart"];

    public string AutostartMinimizedLabel => _localization["Settings.Startup.Minimized"];

    public string AutostartHint => _localization["Settings.Startup.Hint"];

    public string AutostartUnsupportedHint => _localization["Settings.Startup.Unsupported"];

    /// <summary>The version of the running build, as reported by the installer.</summary>
    public string CurrentVersionText => _updates.CurrentVersion;

    /// <summary>Heading of the section with the instructions shared by all agents.</summary>
    public string GlobalSystemPromptLabel => _localization["Settings.GlobalPrompt"];

    /// <summary>Label of the switch that also recognizes text in pictures for a vision model.</summary>
    public string OcrImagesAlwaysLabel => _localization["Settings.Chat.OcrAlwaysLabel"];

    /// <summary>Explains when the switch helps.</summary>
    public string OcrImagesAlwaysHint => _localization["Settings.Chat.OcrAlwaysHint"];

    /// <summary>Heading of the speech synthesis section.</summary>
    public string SpeechLabel => _localization["Settings.Speech.Label"];

    /// <summary>Label of the voice chooser.</summary>
    public string SpeechVoiceLabel => _localization["Settings.Speech.Voice"];

    /// <summary>Explains that one voice is preselected by the ui language.</summary>
    public string SpeechVoiceHint => _localization["Settings.Speech.VoiceHint"];

    /// <summary>Label of the speaking rate slider.</summary>
    public string SpeechRateLabel => _localization["Settings.Speech.Rate"];

    /// <summary>Label of the volume slider.</summary>
    public string SpeechVolumeLabel => _localization["Settings.Speech.Volume"];

    /// <summary>Label of the switch that reads finished answers automatically.</summary>
    public string AutoReadAnswersLabel => _localization["Settings.Speech.AutoRead"];

    /// <summary>Explains what the auto-read switch does.</summary>
    public string AutoReadAnswersHint => _localization["Settings.Speech.AutoReadHint"];

    /// <summary>Shown instead of the controls when the system has no speech engine.</summary>
    public string SpeechUnavailableHint => _localization["Settings.Speech.Unavailable"];

    /// <summary>Explains what the shared instructions are used for.</summary>
    public string GlobalSystemPromptHint => _localization["Settings.GlobalPromptHint"];

    /// <summary>Example text shown while the field is empty.</summary>
    public string GlobalSystemPromptPlaceholder => _localization["Settings.GlobalPromptPlaceholder"];

    /// <summary>Label of the button that inserts a ready-made instruction block.</summary>
    public string InsertGlobalPromptTemplateLabel => _localization["Settings.GlobalPrompt.Insert"];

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

        /// <summary>Asks for a folder and indexes every supported text file below it.</summary>
        /// <param name="cancellationToken">Token to cancel the dialog or the run.</param>
        /// <returns>A task that completes when the section is refreshed.</returns>
        [RelayCommand]
        private async Task AddKnowledgeFolderAsync(CancellationToken cancellationToken)
        {
            if (_rag is null || IsIndexingKnowledge)
            {
                return;
            }

            var folder = await _filePicker
                .PickFolderAsync(_localization["Settings.Knowledge.AddFolder"], null, cancellationToken)
                .ConfigureAwait(true);

            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            IsIndexingKnowledge = true;
            SetKnowledgeStatus("Settings.Knowledge.Indexing");

            try
            {
                var result = await _rag.IndexFolderAsync(folder, cancellationToken).ConfigureAwait(true);

                if (result.IsEmpty)
                {
                    SetKnowledgeStatus("Settings.Knowledge.NothingFound");
                }
                else
                {
                    SetKnowledgeStatus(
                        "Settings.Knowledge.Indexed",
                        result.FilesIndexed,
                        result.FilesUnchanged,
                        result.FilesSkipped,
                        result.Chunks);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                SetKnowledgeStatus("Settings.Knowledge.Failed", ex.Message);
            }
            finally
            {
                IsIndexingKnowledge = false;
                RefreshKnowledgeDocuments();
            }
        }

        /// <summary>Removes one document from the index.</summary>
        /// <param name="item">Row that was clicked.</param>
        [RelayCommand]
        private void RemoveKnowledgeDocument(KnowledgeDocumentItem? item)
        {
            if (_rag is null || item is null)
            {
                return;
            }

            if (_rag.RemoveDocument(item.Source))
            {
                SetKnowledgeStatus("Settings.Knowledge.Removed", item.Name);
            }

            RefreshKnowledgeDocuments();
        }

        /// <summary>Drops every indexed document.</summary>
        [RelayCommand]
        private void ClearKnowledge()
        {
            if (_rag is null)
            {
                return;
            }

            _rag.Clear();
            SetKnowledgeStatus("Settings.Knowledge.Cleared");
            RefreshKnowledgeDocuments();
        }

        /// <summary>Reloads the document list from the index and notifies the derived flags.</summary>
        [RelayCommand]
        private void RefreshKnowledge() => RefreshKnowledgeDocuments();

        /// <summary>Rebuilds the rows of the knowledge section.</summary>
        private void RefreshKnowledgeDocuments()
        {
            KnowledgeDocuments.Clear();

            if (_rag is { IsAvailable: true })
            {
                foreach (var document in _rag.GetDocuments())
                {
                    var detail = _localization.Get(
                        "Settings.Knowledge.DocumentDetail",
                        document.ChunkCount,
                        document.CharacterCount);

                    KnowledgeDocuments.Add(new KnowledgeDocumentItem(
                        document,
                        detail,
                        _localization["Common.Remove"],
                        new RelayCommand<KnowledgeDocumentItem?>(RemoveKnowledgeDocument)));
                }
            }

            OnPropertyChanged(nameof(HasKnowledgeDocuments));
            OnPropertyChanged(nameof(IsKnowledgeEmpty));
            OnPropertyChanged(nameof(IsKnowledgeAvailable));
        }

        private void SetKnowledgeStatus(string key, params object?[] arguments)
        {
            _knowledgeStatusKey = key;
            _knowledgeStatusArguments = arguments;
            KnowledgeStatus = _localization.Get(key, arguments);
        }

        partial void OnKnowledgeStatusChanged(string? value)
            => OnPropertyChanged(nameof(HasKnowledgeStatus));

        partial void OnEmbeddingModelChanged(string value)
        {
            _settings.Current.EmbeddingModel = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            _settings.Save();
            RefreshKnowledgeDocuments();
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

    partial void OnStartWithWindowsChanged(bool value) => ApplyAutostart();

    partial void OnStartMinimizedChanged(bool value) => ApplyAutostart();

    /// <summary>
    /// Brings the autostart entry in line with the settings file after the application started.
    /// The registry can be cleared by another tool between two runs, so the stored choice wins and
    /// the entry is recreated instead of silently showing a switch that no longer does anything.
    /// </summary>
    private void SyncAutostartEntry()
    {
        if (!_autostart.IsSupported)
        {
            return;
        }

        if (StartWithWindows == _autostart.IsEnabled)
        {
            return;
        }

        try
        {
            _autostart.SetEnabled(StartWithWindows, StartMinimized);
        }
        catch (Exception ex)
        {
            SetAutostartStatus("Settings.Startup.Failed", ex.Message);
        }
    }

    private void ApplyAutostart()
    {
        if (!_autostart.IsSupported || _isApplyingAutostart)
        {
            return;
        }

        try
        {
            _autostart.SetEnabled(StartWithWindows, StartMinimized);
            SetAutostartStatus(StartWithWindows
                ? "Settings.Startup.Enabled"
                : "Settings.Startup.Disabled");
        }
        catch (Exception ex)
        {
            SetAutostartStatus("Settings.Startup.Failed", ex.Message);
        }

        _settings.Current.StartWithWindows = StartWithWindows;
        _settings.Current.StartMinimized = StartMinimized;
        _settings.Save();
    }

    private void SetAutostartStatus(string key, params object?[] arguments)
    {
        _autostartStatusKey = key;
        _autostartStatusArguments = arguments;
        AutostartStatus = _localization.Get(key, arguments);
        HasAutostartStatus = true;
    }

    partial void OnSelectedProviderChanged(ProviderOption? value)
    {
        if (value is null || _isApplyingProfile)
        {
            return;
        }

        // Activating persists the choice and announces it, which drops the cached kernel.
        _providers.SetActive(value.Profile.Id);

        ApplyProfileToFields(value.Profile);
        RefreshApiKeyStatus();
        ClearConnectionStatus();
        LoadModelsCommand.Execute(null);
    }

    partial void OnLlmEndpointChanged(string value)
        => SaveSelectedProfile(static (profile, text) => profile.Endpoint = text, value);

    partial void OnLlmModelChanged(string value)
        => SaveSelectedProfile(static (profile, text) => profile.Model = text, value);

    partial void OnApiKeyChanged(string value)
    {
        var profile = SelectedProvider?.Profile;

        if (_isApplyingProfile || profile is null)
        {
            return;
        }

        // Deliberately not persisted: the key only has to reach the running kernel, and the
        // catalog's change notification is what makes it take effect.
        profile.ApiKey = value;
        _providers.NotifyChanged();
        RefreshApiKeyStatus();
    }

    partial void OnSelectedModelChanged(ModelCatalogEntry? value)
    {
        if (value is not null && !_isApplyingProfile)
        {
            LlmModel = value.Id;
        }
    }

    private void SaveSelectedProfile(Action<ModelProviderProfile, string> apply, string value)
    {
        var profile = SelectedProvider?.Profile;

        if (_isApplyingProfile || profile is null)
        {
            return;
        }

        apply(profile, value);

        // Save persists the profile and announces the change, which invalidates the kernel.
        _providers.Save(profile);
    }

    private void ApplyProfileToFields(ModelProviderProfile? profile)
    {
        _isApplyingProfile = true;

        try
        {
            LlmEndpoint = profile?.Endpoint ?? string.Empty;
            LlmModel = profile?.Model ?? string.Empty;
            ApiKey = profile?.ApiKey ?? string.Empty;
            SelectedModel = null;
            Models.Clear();
            ClearModelListStatus();
        }
        finally
        {
            _isApplyingProfile = false;
        }
    }

    partial void OnDataDirectoryChanged(string value)
    {
        _settings.Current.DataDirectory = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        _settings.Save();

        OnPropertyChanged(nameof(EffectiveDataDirectory));
    }

    partial void OnGlobalSystemPromptChanged(string value)
    {
        _settings.Current.GlobalSystemPrompt = value ?? string.Empty;
        _settings.Save();
    }

    partial void OnOcrImagesAlwaysChanged(bool value)
    {
        _settings.Current.OcrImagesAlways = value;
        _settings.Save();
    }

    partial void OnSelectedSpeechVoiceChanged(SpeechVoice? value)
    {
        _settings.Current.SpeechVoiceId = value?.Id;
        _settings.Save();
    }

    partial void OnSpeechRateChanged(double value)
    {
        _settings.Current.SpeechRate = SpeechSynthesisOptions.NormalizeRate(value);
        _settings.Save();
    }

    partial void OnSpeechVolumeChanged(double value)
    {
        _settings.Current.SpeechVolume = SpeechSynthesisOptions.NormalizeVolume(value);
        _settings.Save();
    }

    partial void OnAutoReadAnswersChanged(bool value)
    {
        _settings.Current.AutoReadAnswers = value;
        _settings.Save();
    }

    /// <summary>Fills the voice list and preselects the stored or the best matching voice.</summary>
    /// <returns>A task that completes when the list is populated.</returns>
    private async System.Threading.Tasks.Task LoadSpeechVoicesAsync()
    {
        SpeechVoices.Clear();

        if (!_speech.IsAvailable)
        {
            IsSpeechAvailable = false;
            return;
        }

        IReadOnlyList<SpeechVoice> voices;

        try
        {
            voices = await _speech.GetVoicesAsync(System.Threading.CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception)
        {
            voices = [];
        }

        foreach (var voice in voices)
        {
            SpeechVoices.Add(voice);
        }

        IsSpeechAvailable = SpeechVoices.Count > 0;

        var storedId = _settings.Current.SpeechVoiceId;
        var stored = storedId is null
            ? null
            : SpeechVoices.FirstOrDefault(voice => string.Equals(voice.Id, storedId, StringComparison.Ordinal));

        SelectedSpeechVoice = stored ?? SpeechVoices.FirstOrDefault();
    }

    /// <summary>
    /// Fills the field with a ready-made block that covers the two things users ask for most: the
    /// answer language and the tone. It is a starting point, not a fixed preset - the text stays
    /// editable and is stored as the user's own instruction.
    /// </summary>
    [RelayCommand]
    private void InsertGlobalPromptTemplate() =>
        GlobalSystemPrompt = _localization["Settings.GlobalPrompt.Template"];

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
        var profile = SelectedProvider?.Profile;

        if (profile is null || IsTestingConnection)
        {
            return;
        }

        IsTestingConnection = true;
        SetConnectionStatus("Settings.Connection.Testing");

        try
        {
            // Probing the profile itself means a provider can be tried before it is in use.
            var result = await _probe.ProbeAsync(profile).ConfigureAwait(true);
            var endpoint = string.IsNullOrWhiteSpace(result.Endpoint) ? profile.Endpoint : result.Endpoint;

            if (result.IsReachable)
            {
                SetConnectionStatus("Settings.Connection.Ok", endpoint);
            }
            else
            {
                SetConnectionStatus(
                    "Settings.Connection.Failed",
                    endpoint,
                    _localization[FailureReasonKey(result.Failure)]);
            }
        }
        finally
        {
            IsTestingConnection = false;
        }
    }

    /// <summary>Asks the selected provider which models it offers and fills the dropdown.</summary>
    [RelayCommand]
    private async System.Threading.Tasks.Task LoadModelsAsync()
    {
        var profile = SelectedProvider?.Profile;

        if (profile is null || IsLoadingModels)
        {
            return;
        }

        IsLoadingModels = true;
        SetModelListStatus("Settings.Models.Loading");

        try
        {
            var result = await _catalog.GetModelsAsync(profile).ConfigureAwait(true);

            Models.Clear();

            if (!result.IsSuccess)
            {
                // A missing listing must never block the page: the id stays editable by hand.
                SetModelListStatus("Settings.Models.Failed", _localization[FailureReasonKey(result.Failure)]);
                return;
            }

            foreach (var model in result.Models)
            {
                Models.Add(model);
            }

            SetModelListStatus(
                Models.Count == 0 ? "Settings.Models.Empty" : "Settings.Models.Loaded",
                Models.Count);
        }
        finally
        {
            IsLoadingModels = false;
        }
    }

    /// <summary>
    /// Asks the well-known local endpoints whether a provider is running and offers what answered.
    /// Runs in the background: a machine without LM Studio or Ollama ends with an empty list and a
    /// short note, never with a blocking page.
    /// </summary>
    [RelayCommand]
    private async Task DiscoverLocalProvidersAsync()
    {
        if (IsDiscoveringProviders)
        {
            return;
        }

        IsDiscoveringProviders = true;
        SetDiscoveryStatus("Settings.Discovery.Searching");

        try
        {
            var found = await _discovery.DiscoverAsync().ConfigureAwait(true);

            DiscoveredProviders.Clear();

            foreach (var suggestion in found)
            {
                DiscoveredProviders.Add(new LocalProviderOption(suggestion, _localization));
            }

            SelectedDiscoveredProvider = DiscoveredProviders.FirstOrDefault();

            SetDiscoveryStatus(
                DiscoveredProviders.Count == 0 ? "Settings.Discovery.None" : "Settings.Discovery.Found",
                DiscoveredProviders.Count);
        }
        finally
        {
            IsDiscoveringProviders = false;
        }
    }

    /// <summary>
    /// Applies a discovered provider: its kind selects the profile, its endpoint and model fill the
    /// fields. The order matters - switching the provider first replaces the fields with that
    /// profile's own values, so endpoint and model are written afterwards.
    /// </summary>
    [RelayCommand]
    private void ApplyDiscoveredProvider()
    {
        var suggestion = SelectedDiscoveredProvider?.Suggestion;

        if (suggestion is null)
        {
            return;
        }

        var option = Providers.FirstOrDefault(candidate => candidate.Profile.Kind == suggestion.Kind);

        if (option is null)
        {
            return;
        }

        SelectedProvider = option;
        LlmEndpoint = suggestion.Endpoint;

        if (!string.IsNullOrWhiteSpace(suggestion.SuggestedModel))
        {
            LlmModel = suggestion.SuggestedModel;
        }
    }

    partial void OnSelectedDiscoveredProviderChanged(LocalProviderOption? value)
        => HasSelectedDiscoveredProvider = value is not null;

    private void SetDiscoveryStatus(string key, params object?[] arguments)
    {
        _discoveryStatusKey = key;
        _discoveryStatusArguments = arguments;
        DiscoveryStatus = _localization.Get(key, arguments);
        HasDiscoveryStatus = true;
    }

    private void SetConnectionStatus(string key, params object?[] arguments)
    {
        _connectionStatusKey = key;
        _connectionStatusArguments = arguments;
        ConnectionStatus = _localization.Get(key, arguments);
        HasConnectionStatus = true;
    }
    private void ClearConnectionStatus()
    {
        _connectionStatusKey = null;
        _connectionStatusArguments = [];
        ConnectionStatus = null;
        HasConnectionStatus = false;
    }

    private void SetModelListStatus(string key, params object?[] arguments)
    {
        _modelListStatusKey = key;
        _modelListStatusArguments = arguments;
        ModelListStatus = _localization.Get(key, arguments);
        HasModelListStatus = true;
    }

    private void ClearModelListStatus()
    {
        _modelListStatusKey = null;
        _modelListStatusArguments = [];
        ModelListStatus = null;
        HasModelListStatus = false;
    }

    private void RefreshApiKeyStatus()
    {
        var profile = SelectedProvider?.Profile;

        if (profile is null)
        {
            _apiKeyStatusKey = null;
            ApiKeyStatus = null;
            HasApiKeyStatus = false;
            return;
        }

        _apiKeyStatusKey = profile switch
        {
            { HasApiKey: true } => "Settings.ApiKey.Set",
            { RequiresApiKey: true } => "Settings.ApiKey.Missing",
            _ => "Settings.ApiKey.Optional",
        };

        ApiKeyStatus = _localization[_apiKeyStatusKey];
        HasApiKeyStatus = true;
    }

    private static string FailureReasonKey(LlmConnectionFailureKind failure) => failure switch
    {
        LlmConnectionFailureKind.Unauthorized => "Settings.Connection.Reason.Unauthorized",
        LlmConnectionFailureKind.NotFound => "Settings.Connection.Reason.NotFound",
        LlmConnectionFailureKind.Timeout => "Settings.Connection.Reason.Timeout",
        LlmConnectionFailureKind.Unexpected => "Settings.Connection.Reason.Unexpected",
        _ => "Settings.Connection.Reason.NotReachable",
    };

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        RefreshCultureNames();        RefreshAccentNames();
        RefreshProviderNames();

        foreach (var option in DiscoveredProviders)
        {
            option.Refresh();
        }

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(ThemeLabel));
        OnPropertyChanged(nameof(AccentLabel));
        OnPropertyChanged(nameof(ProviderLabel));
        OnPropertyChanged(nameof(DiscoveryLabel));
        OnPropertyChanged(nameof(DiscoveryHint));
        OnPropertyChanged(nameof(DiscoveryPlaceholder));
        OnPropertyChanged(nameof(DiscoverLocalLabel));
        OnPropertyChanged(nameof(ApplyDiscoveredLabel));
        OnPropertyChanged(nameof(EndpointLabel));
        OnPropertyChanged(nameof(ModelLabel));
        OnPropertyChanged(nameof(ModelHint));
        OnPropertyChanged(nameof(ModelsPlaceholder));
        OnPropertyChanged(nameof(LoadModelsLabel));
        OnPropertyChanged(nameof(ApiKeyLabel));
        OnPropertyChanged(nameof(ApiKeyHint));
        OnPropertyChanged(nameof(TestConnectionLabel));
        OnPropertyChanged(nameof(DataDirectoryLabel));
        OnPropertyChanged(nameof(DataDirectoryHint));
        OnPropertyChanged(nameof(BrowseLabel));
        OnPropertyChanged(nameof(ResetLabel));
        OnPropertyChanged(nameof(EffectiveDataDirectory));
        OnPropertyChanged(nameof(GlobalSystemPromptLabel));
        OnPropertyChanged(nameof(GlobalSystemPromptHint));
        OnPropertyChanged(nameof(GlobalSystemPromptPlaceholder));
        OnPropertyChanged(nameof(InsertGlobalPromptTemplateLabel));
        OnPropertyChanged(nameof(OcrImagesAlwaysLabel));
        OnPropertyChanged(nameof(OcrImagesAlwaysHint));
        OnPropertyChanged(nameof(SpeechLabel));
        OnPropertyChanged(nameof(SpeechVoiceLabel));
        OnPropertyChanged(nameof(SpeechVoiceHint));
        OnPropertyChanged(nameof(SpeechRateLabel));
        OnPropertyChanged(nameof(SpeechVolumeLabel));
        OnPropertyChanged(nameof(AutoReadAnswersLabel));
        OnPropertyChanged(nameof(AutoReadAnswersHint));
        OnPropertyChanged(nameof(SpeechUnavailableHint));
        OnPropertyChanged(nameof(UpdatesLabel));
        OnPropertyChanged(nameof(CheckUpdatesLabel));
        OnPropertyChanged(nameof(UpdateCurrentVersionLabel));
                OnPropertyChanged(nameof(KnowledgeLabel));
                OnPropertyChanged(nameof(EmbeddingModelLabel));
                OnPropertyChanged(nameof(EmbeddingModelHint));
                OnPropertyChanged(nameof(AddKnowledgeFolderLabel));
                OnPropertyChanged(nameof(ClearKnowledgeLabel));
        OnPropertyChanged(nameof(RefreshKnowledgeLabel));
                OnPropertyChanged(nameof(KnowledgeEmptyLabel));
                OnPropertyChanged(nameof(KnowledgeUnavailableHint));
        OnPropertyChanged(nameof(StartupLabel));
        OnPropertyChanged(nameof(AutostartLabel));
        OnPropertyChanged(nameof(AutostartMinimizedLabel));
        OnPropertyChanged(nameof(AutostartHint));
        OnPropertyChanged(nameof(AutostartUnsupportedHint));

        // Re-render the status lines so they follow the language switch as well.
        if (_updateStatusKey is not null)
        {
            UpdateStatus = _localization.Get(_updateStatusKey, _updateStatusArguments);
        }

        if (_connectionStatusKey is not null)
        {
            ConnectionStatus = _localization.Get(_connectionStatusKey, _connectionStatusArguments);
        }

        if (_modelListStatusKey is not null)
        {
            ModelListStatus = _localization.Get(_modelListStatusKey, _modelListStatusArguments);
        }

        if (_discoveryStatusKey is not null)
        {
            DiscoveryStatus = _localization.Get(_discoveryStatusKey, _discoveryStatusArguments);
        }

        if (_autostartStatusKey is not null)
        {
            AutostartStatus = _localization.Get(_autostartStatusKey, _autostartStatusArguments);
        }

                if (_knowledgeStatusKey is not null)
                {
                    KnowledgeStatus = _localization.Get(_knowledgeStatusKey, _knowledgeStatusArguments);
                }

                RefreshKnowledgeDocuments();

        RefreshApiKeyStatus();
    }

    private void RefreshProviderNames()
    {
        foreach (var option in Providers)
        {
            option.RefreshName(_localization);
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

using System;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Updates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Content of the update dialog that appears after the startup check found a newer release.
/// </summary>
public sealed partial class UpdateDialogViewModel : ViewModelBase, IDisposable
{
    private readonly IUpdateService _updates;
    private readonly ILocalizationService _localization;

    // The localization service stores culture handlers weakly, so the view model keeps a strong
    // reference to its own handler and unsubscribes when the dialog closes.
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    [ObservableProperty]
    private string _availableVersion;

    [ObservableProperty]
    private string _currentVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReleaseNotes))]
    private string _releaseNotes;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private bool _hasStatus;

    // Status line is stored as key + arguments so a culture change can re-render it.
    private string? _statusKey;
    private object?[] _statusArguments = [];

    [ObservableProperty]
    private bool _isInstalling;

    /// <summary>Creates the view model from the result of the startup check.</summary>
    /// <param name="updates">Service that performs the install.</param>
    /// <param name="localization">Localization service.</param>
    public UpdateDialogViewModel(IUpdateService updates, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(localization);

        _updates = updates;
        _localization = localization;

        _availableVersion = updates.LastResult.AvailableVersion ?? string.Empty;
        _currentVersion = updates.LastResult.CurrentVersion ?? updates.CurrentVersion;
        _releaseNotes = updates.LastResult.ReleaseNotes ?? string.Empty;

        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;
    }

    /// <summary>Raised when the dialog should close.</summary>
    public event EventHandler? RequestClose;

    /// <summary>Gets the dialog title.</summary>
    public string Heading => _localization["Update.Dialog.HeadingAvailable"];

    /// <summary>Gets the sentence naming found and running version.</summary>
    public string Message => _localization.Get("Update.Dialog.MessageAvailable", AvailableVersion, CurrentVersion);

    /// <summary>Gets the release notes heading.</summary>
    public string ReleaseNotesHeading => _localization["Update.Dialog.ReleaseNotesHeading"];

    /// <summary>Gets the message shown when the release notes are empty or unavailable.</summary>
    public string ReleaseNotesUnavailableMessage => _localization["Update.Dialog.ReleaseNotesUnavailable"];

    /// <summary>Gets a value indicating whether release notes were retrieved.</summary>
    public bool HasReleaseNotes => !string.IsNullOrWhiteSpace(ReleaseNotes);

    /// <summary>Gets the label of the button that downloads and installs the release.</summary>
    public string InstallLabel => _localization["Update.Dialog.Install"];

    /// <summary>Gets the label of the button that dismisses the dialog.</summary>
    public string LaterLabel => _localization["Update.Dialog.Later"];

    /// <summary>Gets the label shown while the download is running.</summary>
    public string DownloadingLabel => _localization["Update.Dialog.Downloading"];

    /// <summary>Closes the dialog without installing.</summary>
    [RelayCommand]
    private void Later() => RequestClose?.Invoke(this, EventArgs.Empty);

    /// <summary>Downloads the release and restarts the application.</summary>
    [RelayCommand]
    private async Task InstallAsync()
    {
        if (IsInstalling)
        {
            return;
        }

        IsInstalling = true;
        SetStatus("Update.Dialog.Downloading");

        try
        {
            var result = await _updates.InstallAsync();

            if (result.IsStarted)
            {
                // The updater takes over the process; the dialog is closed by the shutdown path.
                return;
            }

            if (result.Detail is null)
            {
                SetStatus("Update.Dialog.FailedNoDetail");
            }
            else
            {
                SetStatus("Update.Dialog.Failed", result.Detail);
            }
        }
        catch (Exception ex)
        {
            SetStatus("Update.Dialog.Failed", ex.Message);
        }
        finally
        {
            IsInstalling = false;
        }
    }

    /// <summary>Detaches from the localization service.</summary>
    public void Dispose() => _localization.CultureChanged -= _cultureHandler;

    /// <summary>Renders the status line from a catalog key.</summary>
    private void SetStatus(string key, params object?[] arguments)
    {
        _statusKey = key;
        _statusArguments = arguments;
        StatusMessage = _localization.Get(key, arguments);
        HasStatus = true;
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Heading));
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(ReleaseNotesHeading));
        OnPropertyChanged(nameof(ReleaseNotesUnavailableMessage));
        OnPropertyChanged(nameof(InstallLabel));
        OnPropertyChanged(nameof(LaterLabel));
        OnPropertyChanged(nameof(DownloadingLabel));

        // Re-render a visible status line in the new culture.
        if (_statusKey is not null)
        {
            StatusMessage = _localization.Get(_statusKey, _statusArguments);
        }
    }
}

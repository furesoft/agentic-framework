using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// View model of the permission dialog: one row per declared capability, plus the applying,
/// cancelling and withdrawing actions.
/// </summary>
/// <remarks>
/// The pending state lives in the UI-free <see cref="PluginPermissionEditor"/>, so the dialog
/// behaviour — "nothing applied yet", "cancelled restores the previous approval" — is unit testable
/// without an Avalonia application. This class only adds the commands the buttons bind to.
/// </remarks>
public sealed partial class PluginPermissionDialogViewModel : ObservableObject
{
    private readonly PluginPermissionEditor _editor;

    /// <summary>Initializes a new instance of the <see cref="PluginPermissionDialogViewModel"/> class.</summary>
    /// <param name="request">What the package declares and what is approved right now.</param>
    /// <param name="localization">Localization service for the host's own texts.</param>
    public PluginPermissionDialogViewModel(
        PluginPermissionDialogRequest request,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(localization);

        _editor = new PluginPermissionEditor(request, localization);

        FixedRows = new ObservableCollection<PluginPermissionToggle>(
            _editor.Toggles.Where(static toggle => !toggle.IsCustom));

        CustomRows = new ObservableCollection<PluginPermissionToggle>(
            _editor.Toggles.Where(static toggle => toggle.IsCustom));

        _editor.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(PluginPermissionEditor.IsDirty))
            {
                OnPropertyChanged(nameof(IsDirty));
                ApplyCommand.NotifyCanExecuteChanged();
            }
        };
    }

    /// <summary>Raised when the dialog has to close, with the confirmed selection or <see langword="null"/>.</summary>
    public event EventHandler<PluginPermissionSelection?>? RequestClose;

    /// <summary>Gets the package id.</summary>
    public string PackageId => _editor.PackageId;

    /// <summary>Gets the installed version.</summary>
    public string Version => _editor.Version;

    /// <summary>Gets the localized dialog heading.</summary>
    public string Title => _editor.Title;

    /// <summary>Gets the localized version line.</summary>
    public string VersionText => _editor.VersionText;

    /// <summary>Gets the package author, when one is known.</summary>
    public string Author => _editor.Author ?? string.Empty;

    /// <summary>Gets a value indicating whether the author line is shown.</summary>
    public bool HasAuthor => _editor.HasAuthor;

    /// <summary>Gets the package description, when one is known.</summary>
    public string Description => _editor.Description ?? string.Empty;

    /// <summary>Gets a value indicating whether the description is shown.</summary>
    public bool HasDescription => _editor.HasDescription;

    /// <summary>Gets the localized heading above the fixed capabilities.</summary>
    public string BuiltInHeading => _editor.BuiltInHeading;

    /// <summary>Gets the localized heading above the package's own capabilities.</summary>
    public string CustomHeading => _editor.CustomHeading;

    /// <summary>Gets the localized note that the package supplies its own wording.</summary>
    public string CustomNotice => _editor.CustomNotice;

    /// <summary>Gets the localized empty state.</summary>
    public string EmptyText => _editor.EmptyText;

    /// <summary>Gets the localized warning about rejected declarations.</summary>
    public string InvalidText => _editor.InvalidText;

    /// <summary>Gets a value indicating whether a declaration had to be rejected.</summary>
    public bool HasInvalidDeclarations => _editor.HasInvalidDeclarations;

    /// <summary>Gets the localized hint that changes are still open.</summary>
    public string DirtyText => _editor.DirtyText;

    /// <summary>Gets the localized label of the applying button.</summary>
    public string ApplyLabel => _editor.ApplyLabel;

    /// <summary>Gets the localized label of the cancelling button.</summary>
    public string CancelLabel => _editor.CancelLabel;

    /// <summary>Gets the localized label of the withdrawing button.</summary>
    public string RevokeAllLabel => _editor.RevokeAllLabel;

    /// <summary>Gets the rows for the built-in capabilities the package declares.</summary>
    public ObservableCollection<PluginPermissionToggle> FixedRows { get; }

    /// <summary>Gets the rows for the capabilities the package declares for itself.</summary>
    public ObservableCollection<PluginPermissionToggle> CustomRows { get; }

    /// <summary>Gets a value indicating whether any built-in row is shown.</summary>
    public bool HasFixedRows => FixedRows.Count > 0;

    /// <summary>Gets a value indicating whether any custom row is shown.</summary>
    public bool HasCustomRows => CustomRows.Count > 0;

    /// <summary>Gets a value indicating whether the package declares nothing at all.</summary>
    public bool HasNoRows => !_editor.HasToggles;

    /// <summary>Gets a value indicating whether the pending decision differs from the approval.</summary>
    public bool IsDirty => _editor.IsDirty;

    /// <summary>Gets a value indicating whether there is an approval to withdraw.</summary>
    public bool CanRevokeAll => _editor.HasAnyGrant || _editor.IsDirty;

    /// <summary>Gets a value indicating whether the pending decision can be applied.</summary>
    public bool CanApply => _editor.IsDirty;

    /// <summary>Closes the dialog and reports the confirmed selection. Nothing is persisted here.</summary>
    [RelayCommand(CanExecute = nameof(CanApply))]
    private void Apply() => RequestClose?.Invoke(this, _editor.Selection);

    /// <summary>Restores the approval the dialog was opened with and closes it.</summary>
    [RelayCommand]
    private void Cancel()
    {
        _editor.Cancel();
        RequestClose?.Invoke(this, null);
    }

    /// <summary>Switches every row off; the result still has to be applied.</summary>
    [RelayCommand]
    private void RevokeAll()
    {
        _editor.RevokeAll();
        OnPropertyChanged(nameof(CanRevokeAll));
        OnPropertyChanged(nameof(IsDirty));
        ApplyCommand.NotifyCanExecuteChanged();
    }
}

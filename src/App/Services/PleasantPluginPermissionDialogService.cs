using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.App.Views;
using AvaloniaAgentWorkspace.Core.Interfaces;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Shows the plugin permission dialog as a PleasantUI <see cref="ContentDialog"/> and returns the
/// confirmed selection.
/// </summary>
/// <remarks>
/// The dialog only reports what the user picked: persisting stays with the caller, so a cancelled
/// dialog can never change an approval. PleasantUI's dialog has no title and no button properties,
/// so the heading goes into <see cref="ContentDialog.Content"/> (through the view) and the buttons
/// into <see cref="ContentDialog.BottomPanelContent"/>.
/// </remarks>
public sealed class PleasantPluginPermissionDialogService : IPluginPermissionDialogService
{
    private readonly ILocalizationService _localization;

    /// <summary>
    /// Initializes a new instance of the <see cref="PleasantPluginPermissionDialogService"/> class.
    /// </summary>
    /// <param name="localization">Localization service for the host's own texts.</param>
    public PleasantPluginPermissionDialogService(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
    }

    /// <inheritdoc />
    public async Task<PluginPermissionSelection?> ShowAsync(
        PluginPermissionDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var window = Application.Current?.ApplicationLifetime is
            IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null;

        if (window is null)
        {
            // Without a window there is nothing to show; the caller keeps the current approval.
            return null;
        }

        var viewModel = new PluginPermissionDialogViewModel(request, _localization);
        PluginPermissionSelection? selection = null;

        var dialog = new ContentDialog
        {
            Content = new PluginPermissionDialogView { DataContext = viewModel },
            BottomPanelContent = CreateButtons(viewModel),
        };

        viewModel.RequestClose += (_, result) =>
        {
            selection = result;
            _ = dialog.CloseAsync();
        };

        cancellationToken.ThrowIfCancellationRequested();
        await dialog.ShowAsync(window);

        return selection;
    }

    private static Control CreateButtons(PluginPermissionDialogViewModel viewModel)
    {
        var revokeAll = new Button
        {
            Content = viewModel.RevokeAllLabel,
            Command = viewModel.RevokeAllCommand,
        };

        var cancel = new Button
        {
            Content = viewModel.CancelLabel,
            Command = viewModel.CancelCommand,
            IsCancel = true,
        };

        var apply = new Button
        {
            Content = viewModel.ApplyLabel,
            Command = viewModel.ApplyCommand,
            IsDefault = true,
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };

        panel.Children.Add(revokeAll);
        panel.Children.Add(cancel);
        panel.Children.Add(apply);

        return panel;
    }
}

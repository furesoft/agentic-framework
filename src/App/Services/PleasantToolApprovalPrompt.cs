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
using AvaloniaAgentWorkspace.Core.Models;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Asks the user about a pending tool call through a PleasantUI <see cref="ContentDialog"/>.
/// </summary>
/// <remarks>
/// Anything that prevents showing the dialog - no window, a cancelled request - counts as
/// <see cref="ToolApprovalChoice.Deny"/>: silently running the call would bypass the very choice the
/// user selected in the chat.
/// </remarks>
public sealed class PleasantToolApprovalPrompt : IModalToolApprovalPrompt
{
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="PleasantToolApprovalPrompt"/> class.</summary>
    /// <param name="localization">Localization service for the host's own texts.</param>
    public PleasantToolApprovalPrompt(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
    }

    /// <inheritdoc />
    public bool IsAvailable =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
        desktop.MainWindow is { IsVisible: true };

    /// <inheritdoc />
    public async Task<ToolApprovalChoice> AskAsync(
        ToolApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var window = Application.Current?.ApplicationLifetime is
            IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow
                : null;

        if (window is null || cancellationToken.IsCancellationRequested)
        {
            return ToolApprovalChoice.Deny;
        }

        var viewModel = new ToolApprovalDialogViewModel(request, _localization);
        var choice = ToolApprovalChoice.Deny;

        var dialog = new ContentDialog
        {
            Content = new ToolApprovalDialogView { DataContext = viewModel },
            BottomPanelContent = CreateButtons(viewModel),
        };

        viewModel.RequestClose += (_, result) =>
        {
            choice = result;
            _ = dialog.CloseAsync();
        };

        try
        {
            await dialog.ShowAsync(window);
        }
        catch (OperationCanceledException)
        {
            return ToolApprovalChoice.Deny;
        }

        return choice;
    }

    private static Control CreateButtons(ToolApprovalDialogViewModel viewModel)
    {
        var deny = new Button
        {
            Content = viewModel.DenyLabel,
            Command = viewModel.DenyCommand,
            IsCancel = true,
        };

        var allowOnce = new Button
        {
            Content = viewModel.AllowOnceLabel,
            Command = viewModel.AllowOnceCommand,
        };

        var allowForSession = new Button
        {
            Content = viewModel.AllowForSessionLabel,
            Command = viewModel.AllowForSessionCommand,
            IsDefault = true,
        };

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };

        panel.Children.Add(deny);
        panel.Children.Add(allowOnce);
        panel.Children.Add(allowForSession);

        return panel;
    }
}

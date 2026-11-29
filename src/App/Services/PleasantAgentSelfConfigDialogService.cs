using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.App.Views;
using AvaloniaAgentWorkspace.Core.Interfaces;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Services;

public sealed class PleasantAgentSelfConfigDialogService : IAgentSelfConfigDialogService
{
    private readonly ILocalizationService _localization;

    public PleasantAgentSelfConfigDialogService(ILocalizationService localization)
    {
        _localization = localization;
    }

    public async Task<AgentConfigChangeSelection> ShowAsync(
        AgentConfigChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
            || desktop.MainWindow is null)
            return new AgentConfigChangeSelection(false);

        var viewModel = new AgentConfigChangeDialogViewModel(request, _localization);
        var approved = false;
        var dialog = new ContentDialog
        {
            Content = new AgentConfigChangeDialogView { DataContext = viewModel },
        };

        dialog.BottomPanelContent = CreateButtons(viewModel, dialog, () => approved = true);

        await dialog.ShowAsync(desktop.MainWindow).ConfigureAwait(false);
        return new AgentConfigChangeSelection(approved);
    }

    private Control CreateButtons(
        AgentConfigChangeDialogViewModel viewModel,
        ContentDialog dialog,
        Action approve)
    {
        var apply = new Button
        {
            Content = viewModel.ApplyLabel,
            IsDefault = true,
        };
        apply.Click += (_, _) =>
        {
            approve();
            CloseDialog(dialog);
        };

        var reject = new Button
        {
            Content = viewModel.RejectLabel,
            IsCancel = true,
        };
        reject.Click += (_, _) => CloseDialog(dialog);

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };
        panel.Children.Add(reject);
        panel.Children.Add(apply);
        return panel;
    }

    private static void CloseDialog(ContentDialog dialog)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            _ = dialog.CloseAsync();
            return;
        }
        Dispatcher.UIThread.Post(() => _ = dialog.CloseAsync());
    }
}

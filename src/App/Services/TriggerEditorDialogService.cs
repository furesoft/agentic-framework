using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.App.Views;
using AvaloniaAgentWorkspace.Core.Interfaces;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Shows the automation editor in a PleasantUI <see cref="ContentDialog"/>.
/// </summary>
/// <remarks>
/// The page view model stays the single editing buffer: the dialog only hosts its form and reports
/// the outcome through <see cref="TriggersViewModel.RequestClose"/>.
/// </remarks>
public sealed class TriggerEditorDialogService : ITriggerEditorDialogService
{
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="TriggerEditorDialogService"/> class.</summary>
    /// <param name="localization">Localization service for the dialog's own texts.</param>
    public TriggerEditorDialogService(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
    }

    /// <inheritdoc />
    public bool IsAvailable =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime;

    /// <inheritdoc />
    public async Task<bool> ShowAsync(TriggersViewModel editor)
    {
        ArgumentNullException.ThrowIfNull(editor);

        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return false;
        }

        var window = desktop.MainWindow;

        if (window is null || !window.IsVisible)
        {
            return false;
        }

        var saved = false;

        var dialog = new ContentDialog
        {
            Content = new TriggerEditorView { DataContext = editor },
        };

        dialog.BottomPanelContent = CreateButtons(editor, dialog);

        EventHandler<bool> handler = (_, result) =>
        {
            saved = result;
            CloseDialog(dialog);
        };

        editor.RequestClose += handler;

        try
        {
            await dialog.ShowAsync(window);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            editor.RequestClose -= handler;
        }

        return saved;
    }

    /// <summary>
    /// Closes the dialog on the UI thread.
    /// </summary>
    /// <remarks>
    /// <see cref="ContentDialog.CloseAsync()"/> runs hiding animations and tears down the
    /// <see cref="TopLevel"/> overlay, so it must never be invoked from a background thread.
    /// </remarks>
    private static void CloseDialog(ContentDialog dialog)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            _ = dialog.CloseAsync();
            return;
        }

        Dispatcher.UIThread.Post(() => _ = dialog.CloseAsync());
    }

    private Control CreateButtons(TriggersViewModel editor, ContentDialog dialog)
    {
        var save = new Button
        {
            DataContext = editor,
            IsDefault = true,
            Command = editor.SaveCommand,
        };

        save.Bind(ContentControl.ContentProperty, new Binding(nameof(TriggersViewModel.SaveLabel)));

        var reset = new Button
        {
            DataContext = editor,
            Command = editor.ResetCommand,
            Content = editor.ResetLabel,
        };

        var cancel = new Button
        {
            Content = _localization["Common.Cancel"],
            IsCancel = true,
        };

        // A PleasantUI ContentDialog is not a Window: Button.IsCancel only maps the Escape key to a
        // Click, it does not close anything. Without this handler the dialog would stay open.
        cancel.Click += (_, _) => CloseDialog(dialog);

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };

        panel.Children.Add(reset);
        panel.Children.Add(cancel);
        panel.Children.Add(save);

        return panel;
    }
}

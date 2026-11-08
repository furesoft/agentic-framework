using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data;
using Avalonia.Layout;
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
            BottomPanelContent = CreateButtons(editor),
        };

        EventHandler<bool> handler = (_, result) =>
        {
            saved = result;
            _ = dialog.CloseAsync();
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

    private Control CreateButtons(TriggersViewModel editor)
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

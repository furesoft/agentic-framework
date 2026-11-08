using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Telegram;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Asks the user in a PleasantUI <see cref="ContentDialog"/> whether an unknown Telegram chat may
/// talk to the bot.
/// </summary>
/// <remarks>
/// The bridge polls on a background thread, so everything here is moved onto the UI thread first.
/// When no dialog can be shown the answer is "no": the channel then falls back to telling the chat
/// its own identifier, which keeps a fresh installation workable.
/// </remarks>
public sealed class PleasantTelegramChatApprovalPrompt : ITelegramChatApprovalPrompt
{
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="PleasantTelegramChatApprovalPrompt"/> class.</summary>
    /// <param name="localization">Localization service for the host's own texts.</param>
    public PleasantTelegramChatApprovalPrompt(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Must stay free of Avalonia property reads: the bridge calls this from its polling thread, and
    /// <c>Window.IsVisible</c> is a styled property whose getter calls <c>VerifyAccess()</c>.
    /// The window checks therefore happen inside <see cref="ShowAsync"/>, which runs on the UI thread.
    /// </remarks>
    public bool IsAvailable =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime;

    /// <inheritdoc />
    public async Task<bool> AskAsync(
        TelegramChatApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (Application.Current is null)
        {
            return false;
        }

        if (Dispatcher.UIThread.CheckAccess())
        {
            return await ShowAsync(request, cancellationToken).ConfigureAwait(false);
        }

        // The dispatcher unwraps the returned task, so a single await yields the answer of the dialog.
        return await Dispatcher.UIThread
            .InvokeAsync(() => ShowAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task<bool> ShowAsync(
        TelegramChatApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var window = Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow
            : null;

        if (window is null || !window.IsVisible || cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        var approved = false;
        var dialog = new ContentDialog
        {
            Content = BuildContent(request),
        };

        dialog.BottomPanelContent = BuildButtons(
            close: result =>
            {
                approved = result;
                _ = dialog.CloseAsync(result);
            });

        // The callback runs on whichever thread cancels the token (timer, bridge shutdown), so the
        // dialog must be closed through the dispatcher.
        using var registration = cancellationToken.Register(static state =>
        {
            if (state is not ContentDialog open)
            {
                return;
            }

            Dispatcher.UIThread.Post(
                () =>
                {
                    try
                    {
                        _ = open.CloseAsync();
                    }
                    catch (Exception)
                    {
                        // The dialog is already gone; nothing left to close.
                    }
                },
                DispatcherPriority.Send);
        }, dialog);

        try
        {
            await dialog.ShowAsync(window);
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        return approved;
    }

    private Control BuildContent(TelegramChatApprovalRequest request)
    {
        var name = string.IsNullOrWhiteSpace(request.UserName)
            ? request.ChatTitle
            : request.UserName;

        var panel = new StackPanel
        {
            Spacing = 8,
            MaxWidth = 420,
        };

        var title = new TextBlock
        {
            Text = _localization["Telegram.ChatApproval.Title"],
            FontSize = 18,
            FontWeight = Avalonia.Media.FontWeight.SemiBold,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
        };

        var message = new TextBlock
        {
            Text = _localization.Get(
                "Telegram.ChatApproval.Message",
                string.IsNullOrWhiteSpace(name) ? request.ChatId.ToString() : name,
                request.ChatId.ToString()),
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
        };

        var hint = new TextBlock
        {
            Text = _localization["Telegram.ChatApproval.Hint"],
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            Opacity = 0.7,
            FontSize = 12,
        };

        panel.Children.Add(title);
        panel.Children.Add(message);
        panel.Children.Add(hint);

        return panel;
    }

    private Control BuildButtons(Action<bool> close)
    {
        var denyButton = new Button
        {
            Content = _localization["Telegram.ChatApproval.Deny"],
            IsCancel = true,
        };

        denyButton.Click += (_, _) => close(false);

        var approveButton = new Button
        {
            Content = _localization["Telegram.ChatApproval.Approve"],
            IsDefault = true,
        };

        approveButton.Click += (_, _) => close(true);

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };

        panel.Children.Add(denyButton);
        panel.Children.Add(approveButton);

        return panel;
    }
}

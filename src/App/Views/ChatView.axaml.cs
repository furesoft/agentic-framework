using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AdaptiveCards;
using AdaptiveCards.Rendering.Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Chat page view. Keeps the message list scrolled to the newest entry and opens links of rendered
/// adaptive cards, both of which are pure presentation logic and therefore live in the
/// code-behind.
/// </summary>
public partial class ChatView : UserControl
{
    /// <summary>Distance from the bottom at which the list still counts as pinned to the newest entry.</summary>
    private const double FollowTailThreshold = 32;

    private ChatViewModel? _viewModel;

    /// <summary>
    /// Whether new messages should pull the list down. Cleared as soon as the user scrolls away from
    /// the bottom, so reading older messages is not fought back by an arriving answer.
    /// </summary>
    private bool _followTail = true;

    public ChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;

        // Dropped files are another way into the attachment strip, so the whole page accepts them.
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragEnterHandler(this, OnDragOverHandler);
        DragDrop.AddDragOverHandler(this, OnDragOverHandler);
        DragDrop.AddDragLeaveHandler(this, OnDragLeaveHandler);
        DragDrop.AddDropHandler(this, OnDropHandler);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        Detach();

        _viewModel = DataContext as ChatViewModel;

        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Messages.CollectionChanged += OnMessagesChanged;
        _viewModel.PropertyChanged += OnViewModelChanged;

        foreach (var message in _viewModel.Messages)
        {
            message.PropertyChanged += OnMessageChanged;
        }

        // A session that is already active when the view appears (startup, tray overlay) has to
        // start at its newest message as well.
        ScrollToEndAfterSessionChange();
    }

    private void Detach()
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Messages.CollectionChanged -= OnMessagesChanged;
        _viewModel.PropertyChanged -= OnViewModelChanged;

        foreach (var message in _viewModel.Messages)
        {
            message.PropertyChanged -= OnMessageChanged;
        }

        _viewModel = null;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (var item in e.NewItems)
            {
                if (item is ChatMessageItemViewModel message)
                {
                    message.PropertyChanged += OnMessageChanged;
                }
            }
        }

        ScrollToEnd();
    }

    private void OnMessageChanged(object? sender, PropertyChangedEventArgs e) => ScrollToEnd();

    /// <summary>
    /// Switching the conversation replaces every bubble, so the list has to be re-pinned to the
    /// bottom. Without this a scroll-up in the previous session would keep the new one at its top.
    /// </summary>
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ChatViewModel.ActiveSession))
        {
            ScrollToEndAfterSessionChange();
        }
    }

    /// <summary>
    /// Scrolls to the newest message once the rebuilt bubbles have been measured. The first pass
    /// still sees the extent of the previous conversation, hence the second try after a full
    /// render/layout cycle.
    /// </summary>
    private void ScrollToEndAfterSessionChange()
    {
        _followTail = true;

        Dispatcher.UIThread.Post(
            () =>
            {
                MessageScroller.ScrollToEnd();

                Dispatcher.UIThread.Post(
                    () =>
                    {
                        if (_followTail)
                        {
                            MessageScroller.ScrollToEnd();
                        }
                    },
                    DispatcherPriority.Background);
            },
            DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Keeps the reasoning block pinned to its newest line while the model is still thinking. Only a
    /// growing extent triggers the scroll, so a manual scroll-up by the user is not fought back
    /// until new text actually arrives.
    /// </summary>
    private void OnReasoningScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentDelta.Y > 0 && sender is ScrollViewer viewer)
        {
            viewer.ScrollToEnd();
        }
    }

    private void OnAdaptiveCardAction(object? sender, RoutedAdaptiveActionEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (e.Action is AdaptiveOpenUrlAction openUrl && openUrl.Url is not null)
        {
            Process.Start(new ProcessStartInfo(openUrl.Url.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }

    private void ScrollToEnd()
    {
        if (!_followTail)
        {
            return;
        }

        Dispatcher.UIThread.Post(() => MessageScroller.ScrollToEnd(), DispatcherPriority.Background);
    }

    /// <summary>
    /// Tracks whether the list is still pinned to the bottom and shows the jump buttons only when
    /// the list can actually be scrolled in that direction.
    /// </summary>
    private void OnMessageScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (e.OffsetDelta.Y != 0)
        {
            // Only a real scroll may unpin the list. A growing extent (new bubbles, a measured
            // reasoning block) happens while the offset is still at the old value, and treating
            // that as "the user scrolled away" is what left a freshly opened session at the top.
            _followTail = IsNearBottom();
        }
        else if (e.ExtentDelta.Y > 0 && _followTail)
        {
            MessageScroller.ScrollToEnd();
        }

        ScrollToTopButton.IsVisible = MessageScroller.Offset.Y > 0.5;
        ScrollToBottomButton.IsVisible = !IsNearBottom();
    }

    private bool IsNearBottom()
    {
        var distanceToBottom = MessageScroller.Extent.Height - MessageScroller.Offset.Y - MessageScroller.Viewport.Height;

        return distanceToBottom <= FollowTailThreshold;
    }

    private void OnScrollToTopClick(object? sender, RoutedEventArgs e)
    {
        _followTail = false;
        MessageScroller.Offset = MessageScroller.Offset.WithY(0);
    }

    private void OnScrollToBottomClick(object? sender, RoutedEventArgs e)
    {
        _followTail = true;
        MessageScroller.ScrollToEnd();
    }

    /// <summary>
    /// Only a drag that carries files is accepted, so dragging selected text into the page keeps
    /// its normal behaviour.
    /// </summary>
    private static void OnDragOverHandler(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private static void OnDragLeaveHandler(object? sender, DragEventArgs e)
    {
        e.DragEffects = DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDropHandler(object? sender, DragEventArgs e)
    {
        e.Handled = true;

        if (_viewModel is null || !e.DataTransfer.Contains(DataFormat.File))
        {
            return;
        }

        try
        {
            var files = e.DataTransfer.TryGetFiles();

            if (files is null)
            {
                return;
            }

            _viewModel.AddAttachedFiles(
                files.Select(item => item.TryGetLocalPath())
                     .Where(path => !string.IsNullOrWhiteSpace(path))
                     .Select(path => path!));
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException)
        {
            // The source revoked the drop mid-flight; nothing to report, the strip simply stays.
        }
    }

    /// <summary>
    /// Pastes a screenshot from the clipboard as an attachment. Everything else keeps the normal
    /// text paste, which is why the event is only marked handled when a bitmap was found.
    /// </summary>
    private async void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (_viewModel is null)
        {
            return;
        }

        // While the slash command list is open the keyboard belongs to it: arrows move the
        // highlight, Tab completes the name, Escape closes it and Enter runs the highlighted command.
        if (_viewModel.HasCommandSuggestions)
        {
            switch (e.Key)
            {
                case Key.Down:
                    _viewModel.MoveCommandSelection(1);
                    e.Handled = true;
                    return;

                case Key.Up:
                    _viewModel.MoveCommandSelection(-1);
                    e.Handled = true;
                    return;

                case Key.Tab:
                    _viewModel.AcceptCommandSuggestion();
                    e.Handled = true;
                    return;

                case Key.Escape:
                    _viewModel.DismissCommandSuggestions();
                    e.Handled = true;
                    return;

                case Key.Enter when !e.KeyModifiers.HasFlag(KeyModifiers.Shift):
                    // Completing first keeps both paths identical: what runs is exactly what the
                    // list showed, and a command with a value gets its trailing space.
                    _viewModel.AcceptCommandSuggestion();
                    e.Handled = true;

                    if (_viewModel.SendCommand.CanExecute(null))
                    {
                        _viewModel.SendCommand.Execute(null);
                    }

                    return;
            }
        }

        // The input box is multiline: Enter sends, Shift+Enter inserts a line break (which the
        // TextBox does on its own because AcceptsReturn is enabled).
        if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            e.Handled = true;

            if (_viewModel.SendCommand.CanExecute(null))
            {
                _viewModel.SendCommand.Execute(null);
            }

            return;
        }

        if (e.Key != Key.V
            || !e.KeyModifiers.HasFlag(KeyModifiers.Control)
            || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            return;
        }

        try
        {
            if (await clipboard.TryGetBitmapAsync() is { } bitmap)
            {
                e.Handled = true;

                using var buffer = new MemoryStream();
                bitmap.Save(buffer, PngBitmapEncoderOptions.Default);
                _viewModel.AddPastedImage(buffer.ToArray(), $"image-{DateTime.Now:yyyyMMdd-HHmmss}.png");

                return;
            }

            if (await clipboard.TryGetFilesAsync() is { Length: > 0 } files)
            {
                e.Handled = true;

                _viewModel.AddAttachedFiles(
                    files.Select(item => item.TryGetLocalPath())
                         .Where(path => !string.IsNullOrWhiteSpace(path))
                         .Select(path => path!));
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException)
        {
            // No usable clipboard content; fall back to nothing inserted.
        }
    }
}

using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using AdaptiveCards;
using AdaptiveCards.Rendering.Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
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

        foreach (var message in _viewModel.Messages)
        {
            message.PropertyChanged += OnMessageChanged;
        }
    }

    private void Detach()
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.Messages.CollectionChanged -= OnMessagesChanged;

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
        _followTail = IsNearBottom();
        ScrollToTopButton.IsVisible = MessageScroller.Offset.Y > 0.5;
        ScrollToBottomButton.IsVisible = !_followTail;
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
}

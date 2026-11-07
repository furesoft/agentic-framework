using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using AdaptiveCards;
using Avalonia.Controls;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.Controls;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Chat page view. Keeps the message list scrolled to the newest entry and opens links of rendered
/// adaptive cards, both of which are pure presentation logic and therefore live in the
/// code-behind.
/// </summary>
public partial class ChatView : UserControl
{
    private ChatViewModel? _viewModel;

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

    private void OnAdaptiveCardAction(object? sender, AdaptiveCardActionEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (e.Action is AdaptiveOpenUrlAction openUrl && openUrl.Url is not null)
        {
            Process.Start(new ProcessStartInfo(openUrl.Url.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }

    private void ScrollToEnd() =>
        Dispatcher.UIThread.Post(() => MessageScroller.ScrollToEnd(), DispatcherPriority.Background);
}

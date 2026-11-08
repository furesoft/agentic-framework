using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.Views;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Shows notifications with the notification manager Avalonia brings along. The manager needs a
/// TopLevel, so it hangs on <see cref="NotificationHostWindow"/> - a transparent window that only
/// appears while a toast is on screen and therefore works even when neither the shell window nor
/// the chat overlay is open.
/// </summary>
public sealed class AvaloniaHostNotificationService : IHostNotificationService
{
    /// <summary>How long a plain message stays visible when the request carries no timeout.</summary>
    public static readonly TimeSpan DefaultMessageTimeout = TimeSpan.FromSeconds(6);

    /// <summary>Upper bound for a decision, so a forgotten question cannot live forever.</summary>
    public static readonly TimeSpan DefaultDecisionTimeout = TimeSpan.FromMinutes(5);

    private readonly ILogger<AvaloniaHostNotificationService>? _logger;
    private readonly object _gate = new();

    private NotificationHostWindow? _host;
    private WindowNotificationManager? _manager;
    private DispatcherTimer? _hideTimer;

    /// <summary>Initializes a new instance of the <see cref="AvaloniaHostNotificationService"/> class.</summary>
    /// <param name="logger">Optional logger.</param>
    public AvaloniaHostNotificationService(ILogger<AvaloniaHostNotificationService>? logger = null) =>
        _logger = logger;

    /// <inheritdoc />
    public async Task<NotificationResult> NotifyAsync(
        NotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = request.Validate();

        if (problems.Count > 0)
        {
            _logger?.LogWarning(
                "A notification was not shown because the request is invalid ({Problems}).",
                string.Join(", ", problems));

            return NotificationResult.None;
        }

        if (!request.RequiresDecision)
        {
            ShowMessage(request);
            return NotificationResult.None;
        }

        return await ShowDecisionAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Displays a plain message. Nothing waits for it, so it is posted and forgotten; a failure only
    /// leaves a log entry.
    /// </summary>
    private void ShowMessage(NotificationRequest request)
    {
        try
        {
            Dispatcher.UIThread.Post(() =>
            {
                var manager = EnsureManager();

                if (manager is null)
                {
                    return;
                }

                var timeout = request.Timeout ?? DefaultMessageTimeout;

                manager.Show(
                    new Notification(request.Title, request.Message, MapSeverity(request.Severity)),
                    MapSeverity(request.Severity),
                    timeout);

                ScheduleHide(timeout);
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "The notification could not be displayed.");
        }
    }

    /// <summary>
    /// Displays a decision and completes when the user picked an action or the timeout elapsed.
    /// </summary>
    private async Task<NotificationResult> ShowDecisionAsync(
        NotificationRequest request,
        CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<NotificationResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            await Dispatcher.UIThread.InvokeAsync(() => ShowDecisionCard(request, completion));
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "The decision could not be displayed.");
            return NotificationResult.None;
        }

        var timeout = request.Timeout ?? DefaultDecisionTimeout;

        using var timeoutSource = new CancellationTokenSource(timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutSource.Token);

        await using var registration = linked.Token.Register(() =>
        {
            // Timeout or cancellation: the card goes away and the caller learns that nobody answered.
            Dispatcher.UIThread.Post(CloseAll);
            completion.TrySetResult(NotificationResult.None);
        });

        return await completion.Task.ConfigureAwait(false);
    }

    private void ShowDecisionCard(
        NotificationRequest request,
        TaskCompletionSource<NotificationResult> completion)
    {
        var manager = EnsureManager();

        if (manager is null)
        {
            completion.TrySetResult(NotificationResult.None);
            return;
        }

        var stack = new StackPanel { Spacing = 8, MaxWidth = 340 };

        stack.Children.Add(new TextBlock
        {
            Text = request.Title,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        });

        stack.Children.Add(new TextBlock
        {
            Text = request.Message,
            TextWrapping = TextWrapping.Wrap,
        });

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
        };

        foreach (var action in request.Actions)
        {
            var button = new Button
            {
                Content = action.Text,
                MinWidth = 96,
                HorizontalContentAlignment = HorizontalAlignment.Center,
            };

            button.Click += (_, _) =>
            {
                CloseAll();
                completion.TrySetResult(new NotificationResult(action.Id));
            };

            buttons.Children.Add(button);
        }

        stack.Children.Add(buttons);

        manager.Show(stack, MapSeverity(request.Severity), null, null, () =>
        {
            // The card was closed without a pick: report "nothing chosen" instead of hanging.
            completion.TrySetResult(NotificationResult.None);
            HideWhenIdle();
        });
    }

    /// <summary>Builds the host window and its manager on the UI thread.</summary>
    private WindowNotificationManager? EnsureManager()
    {
        if (_manager is not null)
        {
            ShowHost();
            return _manager;
        }

        try
        {
            var host = new NotificationHostWindow();
            var manager = new WindowNotificationManager(host)
            {
                Position = NotificationPosition.BottomRight,
                MaxItems = 3,
            };

            _host = host;
            _manager = manager;

            ShowHost();

            return manager;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "The notification host window could not be created.");
            return null;
        }
    }

    private void ShowHost()
    {
        if (_host is null)
        {
            return;
        }

        _hideTimer?.Stop();

        if (!_host.IsVisible)
        {
            _host.Show();
        }
    }

    /// <summary>
    /// Hides the host window after the toast disappeared. Without a visible TopLevel the layer would
    /// keep a click-catching surface over the desktop.
    /// </summary>
    private void ScheduleHide(TimeSpan delay)
    {
        _hideTimer ??= new DispatcherTimer();
        _hideTimer.Stop();
        _hideTimer.Interval = delay + TimeSpan.FromMilliseconds(400);
        _hideTimer.Tick += OnHideTimerTick;
        _hideTimer.Start();
    }

    private void OnHideTimerTick(object? sender, EventArgs e)
    {
        if (_hideTimer is not null)
        {
            _hideTimer.Stop();
            _hideTimer.Tick -= OnHideTimerTick;
        }

        HideWhenIdle();
    }

    private void HideWhenIdle()
    {
        if (_host is { IsVisible: true } host)
        {
            host.Hide();
        }
    }

    private void CloseAll()
    {
        try
        {
            _manager?.CloseAll();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "The notification could not be closed.");
        }

        HideWhenIdle();
    }

    private static NotificationType MapSeverity(NotificationSeverity severity) => severity switch
    {
        NotificationSeverity.Success => NotificationType.Success,
        NotificationSeverity.Warning => NotificationType.Warning,
        NotificationSeverity.Error => NotificationType.Error,
        _ => NotificationType.Information,
    };
}

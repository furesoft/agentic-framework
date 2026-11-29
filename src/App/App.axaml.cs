using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.Services;
using AvaloniaAgentWorkspace.App.Theming;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.App.Views;
using AvaloniaAgentWorkspace.Core.DependencyInjection;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Telegram;
using AvaloniaAgentWorkspace.Core.Updates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    private ILocalizationService? _localization;
    private TrayIcon? _trayIcon;
    private ChatOverlayWindow? _overlayWindow;

    // The tray menu entries are kept so a runtime culture change can retitle them.
    private NativeMenuItem? _overlayMenuItem;
    private NativeMenuItem? _agentsMenuItem;
    private NativeMenuItem? _notificationsMenuItem;
    private NativeMenuItem? _automationsMenuItem;
    private NativeMenuItem? _mainWindowMenuItem;
    private NativeMenuItem? _exitMenuItem;

    // The notification submenu mirrors the history; it is rebuilt whenever the history reports a
    // change, which also updates the unread counter in its header.
    private INotificationHistoryService? _notificationHistory;
    private IClassicDesktopStyleApplicationLifetime? _desktop;

    // The agent submenu mirrors the agent store; it is rebuilt whenever the store reports a change.
    private IAgentConfigStore? _agentStore;

    // System-wide shortcut for the overlay; null when the platform has none or the key is taken.
    private GlobalHotkey? _globalHotkey;

    // Set when the user really ends the application (tray menu or system shutdown), so the close
    // handler of the main window can tell that request apart from a plain window close.
    private bool _isExiting;

    // The shell window is created on every start but only becomes the lifetime's main window when
    // it should also appear: a start from the autostart entry stays in the notification area.
    private MainWindow? _mainWindow;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _services = ConfigureServices();

        var localization = _services.GetRequiredService<ILocalizationService>();
        LocalizationLocator.Current = localization;

        ApplyAppearance(_services.GetRequiredService<IAppSettingsService>());

        // Start the reachability check immediately so the chat page already knows whether the
        // configured service answers. The result is published through the service, so the window
        // does not have to wait for it.
        _ = _services.GetRequiredService<ILlmAvailabilityService>().RefreshAsync();

        // Same pattern for the update check: it runs in the background and only opens a dialog
        // when the feed actually offers a newer release.
        _ = CheckForUpdatesAsync();

        // Automations start with the application: a trigger is not bound to an open window, so a
        // schedule has to fire even while the shell window sits in the notification area.
        _services.GetRequiredService<ITriggerScheduler>().Start();

        // The Telegram channel follows the same rule: it belongs to the application, not to the
        // window, so it keeps answering while the shell sits in the notification area. The call is
        // fire-and-forget because a slow network must not delay the window.
        _ = StartTelegramAsync();

        // Decisions that were left unanswered when the application last ended are offered again;
        // the asking caller is gone, so only the history records the answer.
        _ = ReofferOpenDecisionsAsync();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindow = _services.GetRequiredService<MainWindow>();
            _mainWindow = mainWindow;

            // The autostart entry passes --minimized: Avalonia shows the window it finds in
            // MainWindow, so leaving the property empty keeps the window closed until the user
            // picks it from the tray menu or the global shortcut.
            var startMinimized = AutostartCommand.IsStartMinimized(desktop.Args);

            if (!startMinimized)
            {
                desktop.MainWindow = mainWindow;
            }

            // The tray icon and the chat overlay outlive the shell window, so the process ends
            // only when the user asks for it (tray entry or system shutdown).
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            desktop.ShutdownRequested += OnShutdownRequested;

            mainWindow.Closing += OnMainWindowClosing;

            CreateTrayIcon(desktop, localization);
            RegisterGlobalHotkey();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddLogging(builder => builder.AddDebug().SetMinimumLevel(LogLevel.Information));
        services.AddCoreServices();

        // The Telegram channel lives in a project of its own; the app is the only place that knows
        // about the module and pulls it into the container.
        services.AddTelegramModule();

        // The clipboard only exists in the running desktop application.
        services.AddSingleton<IClipboardReader, AvaloniaClipboardReader>();
        services.AddSingleton<IClipboardWriter, AvaloniaClipboardWriter>();

        // Clipboard and bitmap work must run on the UI thread; the core only knows the abstraction.
        services.AddSingleton<IUiThreadDispatcher, AvaloniaUiThreadDispatcher>();

        // Window titles and screenshots come from the operating system, so the plugins can read the
        // context the user is looking at instead of guessing it.
        services.AddSingleton<IWindowEnumerator, Win32WindowEnumerator>();
        services.AddSingleton<IScreenCaptureService, Win32ScreenCaptureService>();

        // Starting programs and typing into them is desktop automation as well, but a destructive
        // one: the core hands the work to these implementations so the plugin never touches Win32.
        services.AddSingleton<IProgramLauncher, WindowsProgramLauncher>();
        services.AddSingleton<IWindowInputService, Win32WindowInputService>();

        // File dialogs need the main window, so the core no-op picker is replaced here.
        services.AddSingleton<IFilePickerService, AvaloniaFilePickerService>();

        // The permission dialog is a PleasantUI ContentDialog, which only exists in the app layer.
        services.AddSingleton<IPluginPermissionDialogService, PleasantPluginPermissionDialogService>();

        services.AddSingleton<IAgentSelfConfigDialogService, PleasantAgentSelfConfigDialogService>();

        // Same for the tool approval question of the chat. Registered as the *modal* interface on
        // purpose: the core router stays the single IToolApprovalPrompt and forwards a request to
        // this dialog only when the run does not come from Telegram.
        services.AddSingleton<IModalToolApprovalPrompt, PleasantToolApprovalPrompt>();
        services.AddSingleton<ITelegramChatApprovalPrompt, PleasantTelegramChatApprovalPrompt>();

        // The automation editor is a ContentDialog as well; the page itself only lists the rules.
        services.AddSingleton<ITriggerEditorDialogService, TriggerEditorDialogService>();

        // The core keeps secrets behind an abstraction so it stays platform neutral; this is the
        // only place that knows about the Windows data protection API.
        services.AddSingleton<ISecretProtector, DpapiSecretProtector>();

        // The only place that knows where Windows keeps its login entries; replaces the core no-op
        // service so the settings page can offer the switch.
        services.AddSingleton<IAutostartService, WindowsAutostartService>();

        // Text recognition needs the WinRT projection, which only this layer references. Registered
        // after the core, so this registration wins over the core no-op engine.
        services.AddSingleton<IOcrService, WindowsOcrService>();

        // QR codes need the imaging projection for the pixels plus the decoder package, which the
        // core must not carry (the CI builds it on Linux). Registered after the core no-op, so this
        // one wins.
        services.AddSingleton<IBarcodeService, WindowsBarcodeService>();

        // Speaking answers uses the same projection and needs no package either; registered after
        // the core no-op, so the Windows engine is the one the chat page receives.
        services.AddSingleton<ISpeechSynthesisService>(sp =>
            new WindowsSpeechSynthesisService(
                sp.GetService<ILogger<WindowsSpeechSynthesisService>>()));

        // The only place that knows about the packaging library: it reads the release feed
        // described by UpdateFeedSettings and replaces the core no-op installer.
        services.AddSingleton<UpdateFeedSettings>(UpdateFeedSettings.Default);
        services.AddSingleton<IUpdateInstaller>(sp => new VelopackUpdateInstaller(
            sp.GetRequiredService<UpdateFeedSettings>(),
            sp.GetService<ILogger<VelopackUpdateInstaller>>()));

        // Notifications and questions are shown by a manager bound to a real window, so the core
        // fallback ("no decision") is replaced here.
        services.AddSingleton<IHostNotificationService>(sp =>
            new AvaloniaHostNotificationService(
                sp.GetService<ILogger<AvaloniaHostNotificationService>>()));

        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<AgentEditorViewModel>();
        services.AddSingleton<PromptBuilderViewModel>();
        services.AddSingleton<PluginMarketplaceViewModel>();
        services.AddSingleton<PluginManagerViewModel>();
        services.AddSingleton<McpServersViewModel>();

        // Built explicitly: the dispatcher is optional, and the log must be the one the kernel writes.
        services.AddSingleton(sp => new ToolInspectorViewModel(
            sp.GetRequiredService<IToolCallLog>(),
            sp.GetRequiredService<ILocalizationService>(),
            sp.GetService<IUiThreadDispatcher>()));

        // Built explicitly as well: prices are optional (a fresh install may not have the model
        // database yet) and the ledger is only updated from the answering thread.
        services.AddSingleton(sp => new CostDashboardViewModel(
            sp.GetRequiredService<IUsageLog>(),
            sp.GetService<IModelMetadataSource>(),
            sp.GetRequiredService<ILocalizationService>(),
            sp.GetService<IUiThreadDispatcher>()));

        services.AddSingleton<TriggersViewModel>();
        services.AddSingleton<TelegramViewModel>();
        services.AddSingleton<NotificationsViewModel>();
        services.AddSingleton<SettingsViewModel>();

                // Built explicitly: the agent store raises its change event from a worker thread, so the
                // page needs the UI dispatcher to rebuild its bound collections.
                services.AddSingleton(sp => new WorkflowsViewModel(
                    sp.GetRequiredService<IWorkflowStore>(),
                    sp.GetRequiredService<IWorkflowService>(),
                    sp.GetRequiredService<IAgentConfigStore>(),
                    sp.GetRequiredService<ILocalizationService>(),
                    sp.GetService<IUiThreadDispatcher>()));

        services.AddSingleton<ToolApprovalsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        // Transient: closing the overlay disposes it, so the next tray click builds a fresh one
        // on the same (singleton) chat view model.
        services.AddTransient<ChatOverlayWindow>();

        // Transient as well: the dialog is built from the result of the check that just ran and
        // disposed when the user closes it.
        services.AddTransient<UpdateDialogViewModel>();
        services.AddTransient<UpdateDialogWindow>();

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Runs the startup update check and offers the found release. Failures stay silent: a missing
    /// or unreachable feed is not worth interrupting the start of the application.
    /// </summary>
    private async System.Threading.Tasks.Task CheckForUpdatesAsync()
    {
        if (_services is null)
        {
            return;
        }

        var updates = _services.GetRequiredService<IUpdateService>();

        try
        {
            await updates.RefreshAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _services.GetService<ILogger<App>>()?.LogWarning(ex, "Update check failed.");
            return;
        }

        if (!updates.LastResult.IsUpdateAvailable)
        {
            return;
        }

        await Dispatcher.UIThread.InvokeAsync(() => ShowUpdateDialog(updates));
    }

    /// <summary>Opens the update dialog on the UI thread.</summary>
    private void ShowUpdateDialog(IUpdateService updates)
    {
        if (_services is null || !updates.LastResult.IsUpdateAvailable)
        {
            return;
        }

        var dialog = _services.GetRequiredService<UpdateDialogWindow>();
        var owner = (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

        if (owner is null || !owner.IsVisible)
        {
            dialog.Show();
            return;
        }

        _ = dialog.ShowDialog(owner);
    }

    /// <summary>
    /// Creates the notification-area icon. A click toggles the chat overlay, the menu offers the
    /// same action plus the shell window and shutdown.
    /// </summary>
    private void CreateTrayIcon(IClassicDesktopStyleApplicationLifetime desktop, ILocalizationService localization)
    {
        var overlayItem = new NativeMenuItem();
        overlayItem.Click += (_, _) => ToggleOverlay();

        // One submenu entry per stored agent, each opening the overlay on that agent.
        var agentsItem = new NativeMenuItem { Menu = new NativeMenu() };

        // The last notifications, so the history is reachable without opening the shell window.
        var notificationsItem = new NativeMenuItem { Menu = new NativeMenu() };

        // Jumps straight to the automation page, so a rule can be checked without digging through
        // the navigation.
        var automationsItem = new NativeMenuItem();
        automationsItem.Click += (_, _) => OpenAutomationsPage();

        var mainWindowItem = new NativeMenuItem();
        mainWindowItem.Click += (_, _) => ShowMainWindow(desktop);

        var exitItem = new NativeMenuItem();
        exitItem.Click += (_, _) => desktop.Shutdown();

        var menu = new NativeMenu();
        menu.Items.Add(overlayItem);
        menu.Items.Add(agentsItem);
        menu.Items.Add(notificationsItem);
        menu.Items.Add(automationsItem);
        menu.Items.Add(mainWindowItem);
        menu.Items.Add(new NativeMenuItemSeparator());
        menu.Items.Add(exitItem);

        _overlayMenuItem = overlayItem;
        _agentsMenuItem = agentsItem;
        _notificationsMenuItem = notificationsItem;
        _automationsMenuItem = automationsItem;
        _mainWindowMenuItem = mainWindowItem;
        _exitMenuItem = exitItem;
        _desktop = desktop;

        _trayIcon = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://AvaloniaAgentWorkspace.App/Assets/app.ico"))),
            Menu = menu,
            IsVisible = true,
        };

        _trayIcon.Clicked += (_, _) => ToggleOverlay();

        _localization = localization;
        localization.CultureChanged += OnCultureChanged;

        _agentStore = _services?.GetService<IAgentConfigStore>();

        if (_agentStore is not null)
        {
            _agentStore.AgentsChanged += OnAgentsChanged;
        }

        _notificationHistory = _services?.GetService<INotificationHistoryService>();

        if (_notificationHistory is not null)
        {
            _notificationHistory.Changed += OnNotificationHistoryChanged;
        }

        ApplyTrayTexts();
        RebuildAgentMenu();
        RebuildNotificationMenu();

        TrayIcon.SetIcons(this, new TrayIcons { _trayIcon });
    }

    /// <summary>
    /// Registers Alt+Space as a system-wide shortcut for the chat overlay. The tray menu stays the
    /// primary entry point: when the key is already owned by another application the registration
    /// fails and only a log entry records it.
    /// </summary>
    private void RegisterGlobalHotkey()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var hotkey = new GlobalHotkey(ToggleOverlay);

        if (!hotkey.TryStart())
        {
            _services?.GetService<ILogger<App>>()?.LogWarning(
                "The global shortcut Alt+Space could not be registered (Win32 error {Error}).",
                hotkey.LastError);

            hotkey.Dispose();
            return;
        }

        _globalHotkey = hotkey;
    }

    private void ToggleOverlay()
    {
        if (_overlayWindow is { IsVisible: true })
        {
            _overlayWindow.Hide();
            return;
        }

        ShowOverlay();
    }

    /// <summary>
    /// Shows the chat overlay, reusing the instance that is already alive so the conversation
    /// survives repeated tray clicks.
    /// </summary>
    private void ShowOverlay()
    {
        if (_services is null)
        {
            return;
        }

        if (_overlayWindow is null)
        {
            _overlayWindow = _services.GetRequiredService<ChatOverlayWindow>();
            _overlayWindow.Closed += OnOverlayClosed;
        }

        _overlayWindow.Show();
        _overlayWindow.Activate();
    }

    /// <summary>
    /// Opens the chat overlay on the agent the user picked in the tray submenu.
    /// </summary>
    /// <param name="agentId">The identifier of the delivered agent.</param>
    private void OpenChatForAgent(string agentId)
    {
        if (_services is null)
        {
            return;
        }

        // A tray pick is a fresh start with that agent, not a reopen of the last conversation.
        _services.GetRequiredService<ChatViewModel>().StartSessionForAgent(agentId);
        ShowOverlay();
    }

    private void OnAgentsChanged(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(RebuildAgentMenu);

    /// <summary>
    /// Mirrors the stored agents into the tray submenu. Without agents the submenu holds a single
    /// disabled entry, so the menu never opens empty.
    /// </summary>
    private void RebuildAgentMenu()
    {
        if (_localization is null || _agentsMenuItem?.Menu is not { } menu)
        {
            return;
        }

        menu.Items.Clear();

        var agents = _agentStore?.Load() ?? [];

        if (agents.Count == 0)
        {
            menu.Items.Add(new NativeMenuItem
            {
                Header = _localization["Tray.Agents.Empty"],
                IsEnabled = false,
            });

            return;
        }

        foreach (var agent in agents)
        {
            var agentId = agent.Id;
            var item = new NativeMenuItem { Header = agent.Name };
            item.Click += (_, _) => OpenChatForAgent(agentId);
            menu.Items.Add(item);
        }
    }

    private void OnNotificationHistoryChanged(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(RebuildNotificationMenu);

    /// <summary>
    /// Mirrors the newest entries of the history into the tray submenu and puts the unread count
    /// into its header. A click opens the shell window on the notification page; without entries
    /// the submenu holds a single disabled hint so it never opens empty.
    /// </summary>
    private void RebuildNotificationMenu()
    {
        if (_localization is null || _notificationsMenuItem?.Menu is not { } menu)
        {
            return;
        }

        menu.Items.Clear();

        var entries = _notificationHistory?.Entries ?? [];

        UpdateNotificationMenuHeader();

        if (entries.Count == 0)
        {
            menu.Items.Add(new NativeMenuItem
            {
                Header = _localization["Tray.Notifications.Empty"],
                IsEnabled = false,
            });

            return;
        }

        // Five entries keep the menu short; the full history lives on the page.
        foreach (var entry in entries.Take(MaxTrayNotifications))
        {
            var header = entry.Title;

            if (string.IsNullOrWhiteSpace(header))
            {
                header = entry.Message;
            }

            header = Truncate(header, 60);

            if (!entry.IsRead)
            {
                header = "• " + header;
            }

            var item = new NativeMenuItem { Header = header };
            item.Click += (_, _) => OpenNotificationsPage();
            menu.Items.Add(item);
        }

        menu.Items.Add(new NativeMenuItemSeparator());

        var openItem = new NativeMenuItem { Header = _localization["Tray.Notifications.Open"] };
        openItem.Click += (_, _) => OpenNotificationsPage();
        menu.Items.Add(openItem);
    }

    /// <summary>Number of entries the tray submenu shows.</summary>
    private const int MaxTrayNotifications = 5;

    private static string Truncate(string text, int maxLength)
    {
        var singleLine = text.ReplaceLineEndings(" ").Trim();

        return singleLine.Length <= maxLength
            ? singleLine
            : singleLine[..(maxLength - 1)] + "…";
    }

    private void UpdateNotificationMenuHeader()
    {
        if (_localization is null || _notificationsMenuItem is null)
        {
            return;
        }

        var unread = _notificationHistory?.UnreadCount ?? 0;

        _notificationsMenuItem.Header = unread > 0
            ? _localization.Get("Tray.Notifications", unread)
            : _localization["Tray.Notifications.None"];
    }

    /// <summary>Opens the shell window and selects the notification centre.</summary>
    private void OpenNotificationsPage()
    {
        if (_desktop is null)
        {
            return;
        }

        ShowMainWindow(_desktop);
        _mainWindow?.ShowNotificationsPage();
    }

    /// <summary>Opens the shell window and selects the automation page.</summary>
    private void OpenAutomationsPage()
    {
        if (_desktop is null)
        {
            return;
        }

        ShowMainWindow(_desktop);
        _mainWindow?.ShowAutomationsPage();
    }

    /// <summary>
    /// Offers the decisions that were still open when the application last ended. Runs in the
    /// background so a slow answer does not delay the start.
    /// </summary>
    private async Task ReofferOpenDecisionsAsync()
    {
        if (_services?.GetService<IOpenDecisionService>() is not { } service)
        {
            return;
        }

        try
        {
            await service.ReofferAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _services?.GetService<ILogger<App>>()?.LogWarning(ex, "Open decisions could not be offered again.");
        }
    }

    private void OnOverlayClosed(object? sender, EventArgs e)
    {
        if (_overlayWindow is not null)
        {
            _overlayWindow.Closed -= OnOverlayClosed;
            _overlayWindow = null;
        }
    }

    /// <summary>
    /// Closing the shell window parks the application in the notification area instead of ending
    /// the process, so the tray icon and an open chat overlay stay usable. Only an explicit exit
    /// request lets the window close for real.
    /// </summary>
    private void OnMainWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        e.Cancel = true;

        if (sender is Window window)
        {
            window.Hide();
        }
    }

    private void OnShutdownRequested(object? sender, ShutdownRequestedEventArgs e)
    {
        // Signals the closing handler that the window may go away for good, then releases the
        // tray icon and the container.
        _isExiting = true;
        OnShutdown();
    }

    private void ShowMainWindow(IClassicDesktopStyleApplicationLifetime desktop)
    {
        // A minimized start leaves MainWindow empty; the first request promotes the window that was
        // created during startup.
        var mainWindow = desktop.MainWindow ?? _mainWindow;

        if (mainWindow is null)
        {
            return;
        }

        desktop.MainWindow ??= mainWindow;
        mainWindow.Show();

        if (mainWindow.WindowState == WindowState.Minimized)
        {
            mainWindow.WindowState = WindowState.Normal;
        }

        mainWindow.Activate();
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        // The tray icon and its native menu live on the UI thread.
        Dispatcher.UIThread.Post(ApplyTrayTexts);
    }

    private void ApplyTrayTexts()
    {
        if (_localization is null)
        {
            return;
        }

        if (_trayIcon is not null)
        {
            _trayIcon.ToolTipText = _localization["Tray.ToolTip"];
        }

        if (_overlayMenuItem is not null)
        {
            _overlayMenuItem.Header = _localization["Tray.OpenOverlay"];
        }

        if (_agentsMenuItem is not null)
        {
            _agentsMenuItem.Header = _localization["Tray.Agents"];
        }

        if (_automationsMenuItem is not null)
        {
            _automationsMenuItem.Header = _localization["Tray.Automations"];
        }

        if (_mainWindowMenuItem is not null)
        {
            _mainWindowMenuItem.Header = _localization["Tray.ShowMainWindow"];
        }

        // The header carries the unread count, so it depends on the history and is refreshed
        // together with the submenu.
        UpdateNotificationMenuHeader();

        if (_exitMenuItem is not null)
        {
            _exitMenuItem.Header = _localization["Tray.Exit"];
        }
    }

    private void OnShutdown()
    {
        // The bridge holds a polling loop; stop it before the container goes away.
        if (_services?.GetService<ITelegramBridge>() is { } telegram)
        {
            try
            {
                telegram.StopAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _services.GetService<ILogger<App>>()?.LogWarning(ex, "Stopping the Telegram bridge failed.");
            }
        }

        // The scheduler holds background loops, file watchers and webhook listeners; stop them
        // before the container goes away.
        if (_services?.GetService<ITriggerScheduler>() is { } scheduler)
        {
            try
            {
                // Triggers bound to the shutdown get their run first, while settings, the kernel and
                // the delivery channel are still alive.
                scheduler.RunShutdownTriggersAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _services.GetService<ILogger<App>>()?.LogWarning(ex, "Running the shutdown triggers failed.");
            }

            try
            {
                scheduler.StopAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _services.GetService<ILogger<App>>()?.LogWarning(ex, "Stopping the trigger scheduler failed.");
            }
        }

        // The system-wide shortcut is bound to a dedicated thread that has to stop with the app.
        if (_globalHotkey is not null)
        {
            _globalHotkey.Dispose();
            _globalHotkey = null;
        }

        // The notification-area icon owns a native handle, so it is released explicitly.
        if (_localization is not null)
        {
            _localization.CultureChanged -= OnCultureChanged;
            _localization = null;
        }

        if (_agentStore is not null)
        {
            _agentStore.AgentsChanged -= OnAgentsChanged;
            _agentStore = null;
        }

        if (_trayIcon is not null)
        {
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        _services?.Dispose();
    }

    private static void ApplyAppearance(IAppSettingsService settings)
    {
        ThemeApplier.Apply(settings.Current.Theme, settings.Current.AccentColor);
    }

    /// <summary>
    /// Starts the Telegram channel with the stored settings. A failure only disables the channel:
    /// a rejected token or a second polling instance must never keep the application from starting.
    /// </summary>
    private async System.Threading.Tasks.Task StartTelegramAsync()
    {
        if (_services is null)
        {
            return;
        }

        var bridge = _services.GetRequiredService<ITelegramBridge>();

        try
        {
            await bridge.ApplySettingsAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _services.GetService<ILogger<App>>()?.LogWarning(ex, "Starting the Telegram bridge failed.");
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.ViewModels;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Main window of the application. <see cref="PleasantWindow"/> provides the
/// PleasantUI title bar the navigation docks to.
/// </summary>
public partial class MainWindow : PleasantWindow
{
    // Navigation entries of the loaded plugins, keyed by their navigation key. The entries are
    // kept so a rebuilt list keeps the page state of the entries that are still there. The items
    // are children of the settings entry: a plugin page is a settings page, not a top-level area.
    private readonly Dictionary<string, NavigationViewItem> _pluginItems =
        new(StringComparer.OrdinalIgnoreCase);

    private MainViewModel? _viewModel;

    public MainWindow()
    {
        InitializeComponent();
    }

    // DI constructor: App.axaml.cs resolves the window through the container.
    public MainWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        // Assigned before the XAML tree is built so the navigation items inherit the data
        // context while they are created and their content bindings resolve right away.
        DataContext = viewModel;
        InitializeComponent();

        _viewModel = viewModel;
        viewModel.PluginPagesChanged += OnPluginPagesChanged;
        RebuildPluginNavigation();
    }

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // Safety net: PleasantUI resolves the content of an item when the selection changes.
        // If the first item was selected before its content binding had a value, the content
        // area stays empty because the selection never changes again. Re-assigning the
        // selection once after loading makes the control resolve the content again.
        if (MainNavigationView.SelectedContent is not null || MainNavigationView.SelectedItem is not { } selected)
        {
            return;
        }

        MainNavigationView.SelectedItem = null;
        MainNavigationView.SelectedItem = selected;
    }

    /// <summary>
    /// Selects the notification centre, so the tray menu can jump straight to the history.
    /// </summary>
    public void ShowNotificationsPage()
    {
        MainNavigationView.SelectedItem = NotificationsNavigationItem;
    }

    /// <summary>
    /// Selects the automation page, so the tray menu can jump straight to the configured rules.
    /// </summary>
    public void ShowAutomationsPage()
    {
        MainNavigationView.SelectedItem = AutomationsNavigationItem;
    }

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PluginPagesChanged -= OnPluginPagesChanged;
            _viewModel = null;
        }

        base.OnClosed(e);
    }

    private void OnPluginPagesChanged(object? sender, EventArgs e)
    {
        // A plugin load finishes on a background thread; navigation items belong to the UI thread.
        Dispatcher.UIThread.Post(RebuildPluginNavigation);
    }

    private void RebuildPluginNavigation()
    {
        if (_viewModel is null)
        {
            return;
        }

        var pages = _viewModel.PluginPages;
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var page in pages)
        {
            keys.Add(page.NavigationKey);

            if (_pluginItems.TryGetValue(page.NavigationKey, out var existing))
            {
                // The plugin may have changed the title of an entry it already contributed.
                existing.Header = page.Title;
                existing.Title = page.Title;
                continue;
            }

            if (PluginViewFactory.TryCreate(page) is not { } content)
            {
                continue;
            }

            var item = new NavigationViewItem
            {
                Header = page.Title,
                Title = page.Title,
                Icon = PluginIconResolver.Resolve(page.IconKey),
                Content = content,
            };

            _pluginItems.Add(page.NavigationKey, item);
            SettingsNavigationItem.Items.Add(item);
        }

        // Entries of plugins that are no longer registered disappear from the navigation.
        foreach (var key in _pluginItems.Keys.Where(key => !keys.Contains(key)).ToArray())
        {
            SettingsNavigationItem.Items.Remove(_pluginItems[key]);
            _pluginItems.Remove(key);
        }

        // Plugin pages are only reachable through the settings container, so it stays expanded as
        // soon as one is there - even when the user folded it earlier.
        if (_pluginItems.Count > 0)
        {
            SettingsNavigationItem.IsExpanded = true;
        }
    }
}
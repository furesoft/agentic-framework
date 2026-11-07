using System;
using Avalonia.Interactivity;
using AvaloniaAgentWorkspace.App.ViewModels;
using PleasantUI.Controls;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Main window of the application. <see cref="PleasantWindow"/> provides the
/// PleasantUI title bar the navigation docks to.
/// </summary>
public partial class MainWindow : PleasantWindow
{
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
}
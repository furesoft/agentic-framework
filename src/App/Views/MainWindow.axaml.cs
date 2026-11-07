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
    public MainWindow(MainViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}
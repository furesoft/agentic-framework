using Avalonia.Controls;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // DI-Konstruktor: App.axaml.cs löst das Fenster über den Container auf.
    public MainWindow(MainViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}
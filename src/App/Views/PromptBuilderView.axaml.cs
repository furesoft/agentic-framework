using Avalonia.Controls;
using Avalonia.Interactivity;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// View for the CO-STAR prompt builder. All behaviour lives in
/// <see cref="ViewModels.PromptBuilderViewModel"/>.
/// </summary>
public partial class PromptBuilderView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="PromptBuilderView"/> class.</summary>
    public PromptBuilderView()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        // The clipboard is only reachable once the window is shown, so the cached value is
        // refreshed after loading; the preview then shows the resolved {{clipboard}} content.
        if (DataContext is PromptBuilderViewModel viewModel)
        {
            viewModel.RefreshVariablesCommand.Execute(null);
        }
    }
}

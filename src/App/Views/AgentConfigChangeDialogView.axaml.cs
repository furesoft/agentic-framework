using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace AvaloniaAgentWorkspace.App.Views;

public partial class AgentConfigChangeDialogView : UserControl
{
    public AgentConfigChangeDialogView()
    {
        InitializeComponent();
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}

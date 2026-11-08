using Avalonia.Controls;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// View for <see cref="ViewModels.McpServersViewModel"/>: lists the configured MCP servers with
/// their discovered tools and offers the form that connects a new one.
/// </summary>
public partial class McpServersView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="McpServersView"/> class.</summary>
    public McpServersView()
    {
        InitializeComponent();
    }
}

using Avalonia.Controls;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Content of the plugin permission dialog. The buttons live in the dialog's bottom panel, so this
/// view only carries the header and the capability rows.
/// </summary>
public partial class PluginPermissionDialogView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="PluginPermissionDialogView"/> class.</summary>
    public PluginPermissionDialogView()
    {
        InitializeComponent();
    }
}

using Avalonia.Controls;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Content of the tool approval dialog. The buttons live in the dialog's bottom panel, so this
/// view only carries the heading and the pending call.
/// </summary>
public partial class ToolApprovalDialogView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="ToolApprovalDialogView"/> class.</summary>
    public ToolApprovalDialogView()
    {
        InitializeComponent();
    }
}

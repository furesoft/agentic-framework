using Avalonia.Controls;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Content of the automation editor dialog. The buttons live in the dialog's bottom panel, so this
/// view only carries the form.
/// </summary>
public partial class TriggerEditorView : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="TriggerEditorView"/> class.</summary>
    public TriggerEditorView()
    {
        InitializeComponent();
    }
}

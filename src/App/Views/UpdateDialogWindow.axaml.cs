using System;
using Avalonia.Controls;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Small modal dialog the startup check opens when a newer release was found. It only hosts the
/// <see cref="UpdateDialogViewModel"/>; the download itself happens in the service behind it.
/// </summary>
public partial class UpdateDialogWindow : Window
{
    private UpdateDialogViewModel? _viewModel;

    public UpdateDialogWindow()
    {
        InitializeComponent();
    }

    /// <summary>DI constructor: the view model arrives resolved from the container.</summary>
    /// <param name="viewModel">Content of the dialog.</param>
    public UpdateDialogWindow(UpdateDialogViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;

        // Assigned before the XAML tree is built so the bindings resolve right away.
        DataContext = viewModel;
        viewModel.RequestClose += OnRequestClose;

        InitializeComponent();
    }

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.RequestClose -= OnRequestClose;
            _viewModel.Dispose();
            _viewModel = null;
        }

        base.OnClosed(e);
    }

    private void OnRequestClose(object? sender, EventArgs e) => Close();
}

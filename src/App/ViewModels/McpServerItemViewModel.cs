using System;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One configured MCP server on the MCP page: its connection state, the discovered tools and the
/// actions that act on it. The text is resolved from the localization catalog on access, so a
/// language switch only needs a notification.
/// </summary>
public sealed partial class McpServerItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly Func<McpServerItemViewModel, Task> _connect;
    private readonly Func<McpServerItemViewModel, Task> _disconnect;
    private readonly Func<McpServerItemViewModel, Task> _remove;

    private McpServerSnapshot _snapshot;
    private bool _isBusy;

    /// <param name="localization">Localization service.</param>
    /// <param name="snapshot">State of the server to display.</param>
    /// <param name="connect">Reconnects the server.</param>
    /// <param name="disconnect">Disconnects the server.</param>
    /// <param name="remove">Disconnects and removes the server.</param>
    public McpServerItemViewModel(
        ILocalizationService localization,
        McpServerSnapshot snapshot,
        Func<McpServerItemViewModel, Task> connect,
        Func<McpServerItemViewModel, Task> disconnect,
        Func<McpServerItemViewModel, Task> remove)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(connect);
        ArgumentNullException.ThrowIfNull(disconnect);
        ArgumentNullException.ThrowIfNull(remove);

        _localization = localization;
        _snapshot = snapshot;
        _connect = connect;
        _disconnect = disconnect;
        _remove = remove;
    }

    /// <summary>Gets the connection data of the server.</summary>
    public McpServerConfiguration Configuration => _snapshot.Configuration;

    /// <summary>Gets the name of the server.</summary>
    public string Name => _snapshot.Configuration.Name;

    /// <summary>Gets a value indicating whether an action is currently running.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanAct));
                ConnectCommand.NotifyCanExecuteChanged();
                DisconnectCommand.NotifyCanExecuteChanged();
                RemoveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether the action buttons may be pressed.</summary>
    public bool CanAct => !IsBusy;

    /// <summary>Gets the localized transport description.</summary>
    public string TransportText => _snapshot.Configuration.Transport == McpTransportKind.Stdio
        ? _localization["Mcp.TransportStdio"]
        : _localization["Mcp.TransportSse"];

    /// <summary>Gets the localized connection state.</summary>
    public string StateText => _snapshot.State switch
    {
        McpConnectionState.Connected => _localization["Mcp.StateConnected"],
        McpConnectionState.Connecting => _localization["Mcp.StateConnecting"],
        McpConnectionState.Failed => _localization["Mcp.StateFailed"],
        _ => _localization["Mcp.StateDisconnected"],
    };

    /// <summary>Gets a value indicating whether the server reports tools.</summary>
    public bool HasTools => _snapshot.Tools.Count > 0;

    /// <summary>Gets the tool names, one per line.</summary>
    public string ToolsText => _snapshot.Tools.Count == 0
        ? _localization["Mcp.NoTools"]
        : string.Join(
            Environment.NewLine,
            _snapshot.Tools.Select(static tool => string.IsNullOrWhiteSpace(tool.Description)
                ? tool.Name
                : $"{tool.Name} — {tool.Description}"));

    /// <summary>Gets a value indicating whether the last attempt failed.</summary>
    public bool HasError => !string.IsNullOrWhiteSpace(_snapshot.Error);

    /// <summary>Gets the localized error label.</summary>
    public string ErrorLabel => _localization["Mcp.Error"];

    /// <summary>Gets the failure message of the last attempt.</summary>
    public string ErrorText => _snapshot.Error ?? string.Empty;

    /// <summary>Replaces the displayed state.</summary>
    /// <param name="snapshot">Fresh state of the server.</param>
    public void Update(McpServerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        _snapshot = snapshot;
        OnPropertyChanged(nameof(Configuration));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(TransportText));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(HasTools));
        OnPropertyChanged(nameof(ToolsText));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(ErrorText));
    }

    /// <summary>Notifies the bound view that the localized texts changed.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(TransportText));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(ToolsText));
        OnPropertyChanged(nameof(ErrorLabel));
    }

    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task ConnectAsync()
    {
        IsBusy = true;
        try
        {
            await _connect(this).ConfigureAwait(true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task DisconnectAsync()
    {
        IsBusy = true;
        try
        {
            await _disconnect(this).ConfigureAwait(true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task RemoveAsync()
    {
        IsBusy = true;
        try
        {
            await _remove(this).ConfigureAwait(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

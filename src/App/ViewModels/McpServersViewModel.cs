using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// MCP page: adds servers by command (stdio) or URL (SSE), shows their connection state and the
/// tools that were discovered for them, and lets the user reconnect, disconnect or remove one.
/// </summary>
public sealed partial class McpServersViewModel : ViewModelBase
{
    private readonly IMcpServerService _servers;
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _serversChangedHandler;

    private string _name = string.Empty;
    private string _command = string.Empty;
    private string _arguments = string.Empty;
    private string _url = string.Empty;
    private bool _isStdioTransport = true;
    private bool _isSseTransport;
    private bool _isBusy;
    private string _statusMessage = string.Empty;
    private bool _isStatusError;

    /// <summary>Initializes a new instance of the <see cref="McpServersViewModel"/> class.</summary>
    /// <param name="servers">Service that owns the configured servers.</param>
    /// <param name="localization">Localization service.</param>
    public McpServersViewModel(IMcpServerService servers, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(servers);
        ArgumentNullException.ThrowIfNull(localization);

        _servers = servers;
        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _serversChangedHandler = OnServersChanged;

        _localization.CultureChanged += _cultureHandler;
        _servers.ServersChanged += _serversChangedHandler;

        Servers.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasServers));

        Reload();

        // Saved servers are reconnected once at page construction; a failing server is reported as
        // failed on the card instead of blocking the UI.
        _ = ConnectSavedServersAsync();
    }

    /// <summary>Gets the configured servers.</summary>
    public ObservableCollection<McpServerItemViewModel> Servers { get; } = [];

    /// <summary>Gets a value indicating whether any server is configured.</summary>
    public bool HasServers => Servers.Count > 0;

    /// <summary>Gets a value indicating whether an add or test is running.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                AddCommand.NotifyCanExecuteChanged();
                TestCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether the action buttons may be pressed.</summary>
    public bool CanAct => !IsBusy;

    /// <summary>Gets or sets the name of the server to add.</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>Gets or sets the command of a stdio server.</summary>
    public string Command
    {
        get => _command;
        set => SetProperty(ref _command, value);
    }

    /// <summary>Gets or sets the space separated arguments of a stdio server.</summary>
    public string Arguments
    {
        get => _arguments;
        set => SetProperty(ref _arguments, value);
    }

    /// <summary>Gets or sets the URL of an SSE server.</summary>
    public string Url
    {
        get => _url;
        set => SetProperty(ref _url, value);
    }

    /// <summary>Gets or sets a value indicating whether a local process is used.</summary>
    public bool IsStdioTransport
    {
        get => _isStdioTransport;
        set
        {
            if (SetProperty(ref _isStdioTransport, value) && value)
            {
                IsSseTransport = false;
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether a remote SSE endpoint is used.</summary>
    public bool IsSseTransport
    {
        get => _isSseTransport;
        set
        {
            if (SetProperty(ref _isSseTransport, value) && value)
            {
                IsStdioTransport = false;
            }
        }
    }

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["Mcp.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["Mcp.Description"];

    /// <summary>Gets the localized heading of the add form.</summary>
    public string AddHeading => _localization["Mcp.AddHeading"];

    /// <summary>Gets the localized heading of the server list.</summary>
    public string ServersHeading => _localization["Mcp.Servers"];

    /// <summary>Gets the localized empty state text.</summary>
    public string EmptyState => _localization["Mcp.Empty"];

    /// <summary>Gets the localized server count.</summary>
    public string CountText => _localization.Get("Mcp.Count", Servers.Count);

    /// <summary>Gets the localized label of the add button.</summary>
    public string AddLabel => _localization["Mcp.Add"];

    /// <summary>Gets the localized label of the test button.</summary>
    public string TestLabel => _localization["Mcp.Test"];

    /// <summary>Gets the localized label of the reload button.</summary>
    public string RefreshLabel => _localization["Mcp.Refresh"];

    /// <summary>Gets the status message of the last action, or an empty string.</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    /// <summary>Gets a value indicating whether a status message is shown.</summary>
    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>Gets a value indicating whether the status message reports a failure.</summary>
    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
    }

    private bool CanSubmit => !IsBusy && !string.IsNullOrWhiteSpace(Name);

    /// <summary>Connects the entered server and persists it.</summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task AddAsync()
    {
        if (!TryBuildConfiguration(out var configuration, out var errorKey))
        {
            ShowError(_localization[errorKey!]);
            return;
        }

        IsBusy = true;
        try
        {
            var snapshot = await _servers.ConnectAsync(configuration).ConfigureAwait(true);
            if (snapshot.State == McpConnectionState.Failed)
            {
                ShowError(_localization.Get("Mcp.AddFailed", snapshot.Error ?? string.Empty));
            }
            else
            {
                StatusMessage = string.Empty;
                ResetForm();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Connects the entered server once without saving it and reports the found tools.</summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task TestAsync()
    {
        if (!TryBuildConfiguration(out var configuration, out var errorKey))
        {
            ShowError(_localization[errorKey!]);
            return;
        }

        IsBusy = true;
        try
        {
            var tools = await _servers.TestAsync(configuration).ConfigureAwait(true);
            StatusMessage = _localization.Get("Mcp.TestSucceeded", tools.Count);
            IsStatusError = false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            ShowError(_localization.Get("Mcp.TestFailed", exception.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Rebuilds the list from the service state.</summary>
    [RelayCommand]
    private void Refresh()
    {
        OnServersChanged(this, EventArgs.Empty);
    }

    private async Task ConnectSavedServersAsync()
    {
        try
        {
            await _servers.ConnectEnabledAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            ShowError(_localization.Get("Mcp.AddFailed", exception.Message));
        }
    }

    private void OnServersChanged(object? sender, EventArgs e)
    {
        if (!Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(Reload);
            return;
        }

        Reload();
    }

    private void Reload()
    {
        var existing = Servers.ToDictionary(static item => item.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var snapshot in _servers.Servers)
        {
            if (existing.TryGetValue(snapshot.Configuration.Name, out var item))
            {
                item.Update(snapshot);
                continue;
            }

            Servers.Add(new McpServerItemViewModel(
                _localization,
                snapshot,
                ConnectItemAsync,
                DisconnectItemAsync,
                RemoveItemAsync));
        }

        // Servers removed in the service have to disappear here as well.
        var names = _servers.Servers
            .Select(static snapshot => snapshot.Configuration.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var stale in Servers.Where(item => !names.Contains(item.Name)).ToList())
        {
            Servers.Remove(stale);
        }

        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(HasServers));
    }

    private Task ConnectItemAsync(McpServerItemViewModel item) =>
        _servers.ConnectAsync(item.Configuration);

    private Task DisconnectItemAsync(McpServerItemViewModel item) =>
        _servers.DisconnectAsync(item.Name);

    private Task RemoveItemAsync(McpServerItemViewModel item) =>
        _servers.RemoveAsync(item.Name);

    private bool TryBuildConfiguration(out McpServerConfiguration configuration, out string? errorKey)
    {
        configuration = new McpServerConfiguration
        {
            Name = Name.Trim(),
            Transport = IsSseTransport ? McpTransportKind.Sse : McpTransportKind.Stdio,
            Command = IsSseTransport ? null : Command.Trim(),
            Arguments = IsSseTransport ? [] : SplitArguments(Arguments),
            Url = IsSseTransport ? Url.Trim() : null,
            IsEnabled = true,
        };

        if (string.IsNullOrWhiteSpace(configuration.Name))
        {
            errorKey = "Mcp.NameRequired";
            return false;
        }

        if (configuration.Transport == McpTransportKind.Stdio && string.IsNullOrWhiteSpace(configuration.Command))
        {
            errorKey = "Mcp.CommandRequired";
            return false;
        }

        if (configuration.Transport == McpTransportKind.Sse &&
            !Uri.TryCreate(configuration.Url, UriKind.Absolute, out _))
        {
            errorKey = "Mcp.UrlRequired";
            return false;
        }

        errorKey = null;
        return true;
    }

    /// <summary>
    /// Splits the argument line the way a shell would for simple cases: whitespace separates,
    /// single or double quotes group a value and are dropped.
    /// </summary>
    private static List<string> SplitArguments(string? line)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(line))
        {
            return result;
        }

        var buffer = new System.Text.StringBuilder();
        var quote = '\0';

        foreach (var character in line)
        {
            if (quote != '\0')
            {
                if (character == quote)
                {
                    quote = '\0';
                }
                else
                {
                    buffer.Append(character);
                }

                continue;
            }

            if (character is '"' or '\'')
            {
                quote = character;
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                if (buffer.Length > 0)
                {
                    result.Add(buffer.ToString());
                    buffer.Clear();
                }

                continue;
            }

            buffer.Append(character);
        }

        if (buffer.Length > 0)
        {
            result.Add(buffer.ToString());
        }

        return result;
    }

    private void ResetForm()
    {
        Name = string.Empty;
        Command = string.Empty;
        Arguments = string.Empty;
        Url = string.Empty;
    }

    private void ShowError(string message)
    {
        StatusMessage = message;
        IsStatusError = true;
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(AddHeading));
        OnPropertyChanged(nameof(ServersHeading));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(AddLabel));
        OnPropertyChanged(nameof(TestLabel));
        OnPropertyChanged(nameof(RefreshLabel));

        foreach (var item in Servers)
        {
            item.RefreshLocalizedText();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Chat page: message history, streamed answers from the active provider and a stop button.
/// The active agent can be switched while a conversation is open; the next request then uses
/// that agent's model, temperature, system prompt and plugin selection.
/// </summary>
public sealed partial class ChatViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly ISemanticKernelService _kernel;
    private readonly IAgentConfigStore _agentStore;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _agentsChangedHandler;

    private CancellationTokenSource? _cancellation;
    private bool _isReloadingAgents;

    /// <summary>Initializes a new instance of the <see cref="ChatViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="kernel">Kernel service used to stream answers.</param>
    /// <param name="agentStore">Store that supplies the selectable agents.</param>
    public ChatViewModel(
        ILocalizationService localization,
        ISemanticKernelService kernel,
        IAgentConfigStore agentStore)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(agentStore);

        _localization = localization;
        _kernel = kernel;
        _agentStore = agentStore;

        // The localization service keeps culture handlers in a weak-reference list,
        // so a plain lambda/method group would be collected. Holding the delegate here
        // keeps the subscription alive for the lifetime of the view model.
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        _agentsChangedHandler = OnAgentsChanged;
        _agentStore.AgentsChanged += _agentsChangedHandler;

        Messages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        Agents.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasAgents));

        ReloadAgents();
    }

    /// <summary>Gets the rendered message history.</summary>
    public ObservableCollection<ChatMessageItemViewModel> Messages { get; } = [];

    /// <summary>Gets the agents offered by the switcher.</summary>
    public ObservableCollection<AgentConfig> Agents { get; } = [];

    /// <summary>Gets a value indicating whether at least one agent exists.</summary>
    public bool HasAgents => Agents.Count > 0;

    /// <summary>Gets a value indicating whether the history is empty.</summary>
    public bool IsEmpty => Messages.Count == 0;

    /// <summary>Gets a value indicating whether a status message is shown.</summary>
    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["Chat.Title"];

    /// <summary>Gets the localized watermark of the input box.</summary>
    public string InputPlaceholder => _localization["Chat.InputPlaceholder"];

    /// <summary>Gets the localized send label.</summary>
    public string SendLabel => _localization["Chat.Send"];

    /// <summary>Gets the localized stop label.</summary>
    public string StopLabel => _localization["Chat.Stop"];

    /// <summary>Gets the localized clear label.</summary>
    public string ClearLabel => _localization["Chat.Clear"];

    /// <summary>Gets the localized empty-state text.</summary>
    public string EmptyState => _localization["Chat.EmptyState"];

    /// <summary>Gets the localized label in front of the agent switcher.</summary>
    public string AgentLabel => _localization["Chat.AgentLabel"];

    /// <summary>Gets the localized placeholder of the agent switcher.</summary>
    public string AgentPlaceholder => _localization["Chat.AgentPlaceholder"];

    /// <summary>Gets the localized hint shown when no agent exists yet.</summary>
    public string NoAgentsHint => _localization["Chat.NoAgents"];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private string _input = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string? _statusMessage;

    [ObservableProperty]
    private AgentConfig? _selectedAgent;

    /// <summary>Sends the current input and streams the answer into the history.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        var text = Input.Trim();

        if (text.Length == 0)
        {
            return;
        }

        Input = string.Empty;
        StatusMessage = null;
        IsBusy = true;

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        var history = new List<ChatMessageModel>(Messages.Count + 1);

        foreach (var message in Messages)
        {
            history.Add(message.ToModel());
        }

        var userMessage = new ChatMessageItemViewModel(_localization, ChatRole.User, text);
        Messages.Add(userMessage);
        history.Add(userMessage.ToModel());

        var answer = new ChatMessageItemViewModel(_localization, ChatRole.Assistant);
        Messages.Add(answer);

        var builder = new StringBuilder(256);

        try
        {
            await foreach (var fragment in _kernel.StreamAsync(history, SelectedAgent, cancellation.Token))
            {
                builder.Append(fragment);
                answer.Content = builder.ToString();
            }
        }
        catch (OperationCanceledException)
        {
            StatusMessage = _localization["Chat.Cancelled"];

            if (builder.Length == 0)
            {
                Messages.Remove(answer);
            }
        }
        catch (Exception exception)
        {
            StatusMessage = _localization.Get("Chat.SendFailed", exception.Message);
            Messages.Remove(answer);
        }
        finally
        {
            _cancellation = null;
            cancellation.Dispose();
            IsBusy = false;
        }
    }

    private bool CanSend() => !IsBusy && !string.IsNullOrWhiteSpace(Input);

    /// <summary>Cancels the running streaming request.</summary>
    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop() => _cancellation?.Cancel();

    private bool CanStop() => IsBusy;

    /// <summary>Removes the whole history.</summary>
    [RelayCommand]
    private void Clear()
    {
        Messages.Clear();
        StatusMessage = null;
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(InputPlaceholder));
        OnPropertyChanged(nameof(SendLabel));
        OnPropertyChanged(nameof(StopLabel));
        OnPropertyChanged(nameof(ClearLabel));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(AgentLabel));
        OnPropertyChanged(nameof(AgentPlaceholder));
        OnPropertyChanged(nameof(NoAgentsHint));

        foreach (var message in Messages)
        {
            message.RefreshLocalizedText();
        }
    }

    private void OnAgentsChanged(object? sender, EventArgs args) => ReloadAgents();

    /// <summary>
    /// Reloads the agent list from the store and keeps the current selection, so a switch
    /// made in the agent editor does not reset the chooser.
    /// </summary>
    private void ReloadAgents()
    {
        var previousId = SelectedAgent?.Id;

        _isReloadingAgents = true;

        try
        {
            Agents.Clear();

            foreach (var agent in _agentStore.Load())
            {
                Agents.Add(agent);
            }

            SelectedAgent = Agents.FirstOrDefault(agent => string.Equals(agent.Id, previousId, StringComparison.Ordinal))
                ?? Agents.FirstOrDefault();
        }
        finally
        {
            _isReloadingAgents = false;
        }
    }

    partial void OnSelectedAgentChanged(AgentConfig? value)
    {
        if (_isReloadingAgents || value is null)
        {
            return;
        }

        // The switch is intentionally announced: it applies to the next message only,
        // the messages already in the history keep the configuration they were sent with.
        StatusMessage = _localization.Get("Chat.AgentSwitched", value.Name);
    }
}

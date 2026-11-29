using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Workflows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Workflow page: manages the saved pipelines and runs one against a typed input. Saving happens on
/// every edit, so a run always uses exactly what the page shows.
/// </summary>
public sealed partial class WorkflowsViewModel : ViewModelBase
{
    private readonly IWorkflowStore _store;
    private readonly IWorkflowService _runner;
    private readonly IAgentConfigStore _agents;
    private readonly ILocalizationService _localization;
        private readonly IUiThreadDispatcher? _uiDispatcher;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _agentsChangedHandler;
    private bool _isLoading;
    private CancellationTokenSource? _runCancellation;
    private IReadOnlyList<WorkflowStepResult> _lastResults = [];

    /// <summary>Creates the page.</summary>
    /// <param name="store">Persistence of the workflow definitions.</param>
    /// <param name="runner">Service that executes a pipeline.</param>
    /// <param name="agents">Source of the selectable agents.</param>
    /// <param name="localization">Localization service.</param>
        /// <param name="uiDispatcher">
        /// Optional dispatcher: the agent store raises its change event on a worker thread, and the page
        /// rebuilds bound collections, so the refresh has to hop back to the UI thread.
        /// </param>
    public WorkflowsViewModel(
        IWorkflowStore store,
        IWorkflowService runner,
        IAgentConfigStore agents,
            ILocalizationService localization,
            IUiThreadDispatcher? uiDispatcher = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(localization);

        _store = store;
        _runner = runner;
        _agents = agents;
        _localization = localization;
            _uiDispatcher = uiDispatcher;

        Workflows.CollectionChanged += OnWorkflowsChanged;

        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        _agentsChangedHandler = OnAgentsChanged;
        _agents.AgentsChanged += _agentsChangedHandler;

        LoadWorkflows();
    }

    /// <summary>Gets the saved workflows.</summary>
    public ObservableCollection<WorkflowItemViewModel> Workflows { get; } = [];

    /// <summary>Gets the agents a step can use.</summary>
    public ObservableCollection<AgentChoiceOption> AgentChoices { get; } = [];

    /// <summary>Gets the rows of the last run.</summary>
    public ObservableCollection<WorkflowResultItemViewModel> RunResults { get; } = [];

    /// <summary>Gets or sets the input handed to the first step.</summary>
    [ObservableProperty]
    private string _runInput = string.Empty;

    /// <summary>Gets or sets the selected workflow.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(DeleteWorkflowCommand))]
    [NotifyCanExecuteChangedFor(nameof(RunWorkflowCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddStepCommand))]
    private WorkflowItemViewModel? _selectedWorkflow;

    partial void OnSelectedWorkflowChanged(WorkflowItemViewModel? value)
    {
        RefreshValidation();
        RunResults.Clear();
        RunStatus = null;
        _lastResults = [];
    }

    /// <summary>Gets or sets the status line of the last action.</summary>
    [ObservableProperty]
    private string? _runStatus;

    /// <summary>Gets or sets a value indicating whether a run is in flight.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunWorkflowCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelRunCommand))]
    private bool _isRunning;

    /// <summary>Gets a value indicating whether a workflow is selected.</summary>
    public bool HasSelection => SelectedWorkflow is not null;

    /// <summary>Gets a value indicating whether a run can be cancelled.</summary>
    public bool CanCancelRun => IsRunning;

    /// <summary>Gets a value indicating whether a status line is visible.</summary>
    public bool HasRunStatus => !string.IsNullOrEmpty(RunStatus);

    /// <summary>Gets a value indicating whether the selected workflow has validation findings.</summary>
    public bool HasValidationIssues => ValidationIssues.Count > 0;

    /// <summary>Gets the localized validation findings of the selected workflow.</summary>
    public ObservableCollection<string> ValidationIssues { get; } = [];

    /// <summary>Gets a value indicating whether the selected workflow can be run.</summary>
    public bool CanRunSelected => SelectedWorkflow is not null && ValidationIssues.Count == 0;

    /// <summary>Gets the page title.</summary>
    public string Title => _localization["Nav.Workflows"];

    /// <summary>Gets the page description.</summary>
    public string Description => _localization["Workflows.Description"];

    /// <summary>Gets the label of the new button.</summary>
    public string NewLabel => _localization["AgentEditor.NewAgent"];

    /// <summary>Gets the label of the delete button.</summary>
    public string DeleteLabel => _localization["AgentEditor.DeleteAgent"];

    /// <summary>Gets the label of the add-step button.</summary>
    public string AddStepLabel => _localization["Workflows.AddStep"];

    /// <summary>Gets the label of the run button.</summary>
    public string RunLabel => _localization["Workflows.Run"];

    /// <summary>Gets the label of the cancel button.</summary>
    public string CancelLabel => _localization["Common.Cancel"];

    /// <summary>Gets the label of the input field.</summary>
    public string RunInputLabel => _localization["Workflows.Input"];

    /// <summary>Gets the label of the name field.</summary>
    public string NameLabel => _localization["AgentEditor.Name"];

    /// <summary>Gets the label of the description field.</summary>
    public string DescriptionLabel => _localization["AgentEditor.DescriptionLabel"];

    /// <summary>Gets the hint of the instruction field.</summary>
    public string InstructionHint => _localization["Workflows.InstructionHint"];

    /// <summary>Gets the label of the result panel.</summary>
    public string ResultsLabel => _localization["Workflows.Results"];

    /// <summary>Gets a value indicating whether no workflow exists yet.</summary>
    public bool IsEmpty => Workflows.Count == 0;

    /// <summary>Creates an empty workflow with one step.</summary>
    [RelayCommand]
    private void NewWorkflow()
    {
        var workflow = new WorkflowItemViewModel
        {
            Name = _localization["Workflows.NewName"],
        };

        Workflows.Add(workflow);
        SelectedWorkflow = workflow;
        AddStepToSelected();
    }

    /// <summary>Removes the selected workflow.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void DeleteWorkflow()
    {
        if (SelectedWorkflow is null)
        {
            return;
        }

        var index = Workflows.IndexOf(SelectedWorkflow);
        Workflows.Remove(SelectedWorkflow);
        SelectedWorkflow = Workflows.Count == 0
            ? null
            : Workflows[Math.Clamp(index, 0, Workflows.Count - 1)];
    }

    /// <summary>Appends a step to the selected workflow.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void AddStep()
    {
        if (SelectedWorkflow is null)
        {
            return;
        }

        if (SelectedWorkflow.Steps.Count >= WorkflowValidator.MaxSteps)
        {
            RunStatus = _localization.Get("Workflows.TooManySteps", WorkflowValidator.MaxSteps);
            return;
        }

        var step = new WorkflowStepItemViewModel(
            Guid.NewGuid().ToString("N"),
            AgentChoices,
            AgentChoices.Count > 0 ? AgentChoices[0].Id : string.Empty,
            string.Empty,
            MoveStepUp,
            MoveStepDown,
            RemoveStep);

        step.PropertyChanged += OnStepChanged;
        SelectedWorkflow.Steps.Add(step);
        SelectedWorkflow.RenumberSteps();
        RefreshValidation();
        Persist();
    }

    /// <summary>Runs the selected workflow with the typed input.</summary>
    /// <returns>A task that completes when the run finished.</returns>
    [RelayCommand(CanExecute = nameof(CanRunSelected))]
    private async Task RunWorkflowAsync()
    {
        if (SelectedWorkflow is null || IsRunning || !CanRunSelected)
        {
            return;
        }

        IsRunning = true;
        RunStatus = _localization["Workflows.Running"];
        RunResults.Clear();
        _runCancellation = new CancellationTokenSource();

        try
        {
            var result = await _runner
                .RunAsync(SelectedWorkflow.ToModel(), RunInput, progress: null, _runCancellation.Token)
                .ConfigureAwait(true);

            _lastResults = result.Steps;
            RenderResults();
            RunStatus = _localization[result.Status switch
            {
                WorkflowRunStatus.Succeeded => "Workflows.Finished",
                WorkflowRunStatus.Cancelled => "Workflows.Cancelled",
                _ => "Workflows.Failed",
            }];
        }
        catch (Exception ex)
        {
            RunStatus = _localization.Get("Workflows.RunFailed", ex.Message);
        }
        finally
        {
            _runCancellation?.Dispose();
            _runCancellation = null;
            IsRunning = false;
        }
    }

    /// <summary>Stops the running pipeline.</summary>
    [RelayCommand(CanExecute = nameof(CanCancelRun))]
    private void CancelRun() => _runCancellation?.Cancel();

    partial void OnIsRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(CanCancelRun));
        CancelRunCommand.NotifyCanExecuteChanged();
    }

    partial void OnRunStatusChanged(string? value) => OnPropertyChanged(nameof(HasRunStatus));

    private void AddStepToSelected() => AddStep();

    private void MoveStepUp(WorkflowStepItemViewModel step)
    {
        if (SelectedWorkflow is null)
        {
            return;
        }

        var index = SelectedWorkflow.Steps.IndexOf(step);
        if (index <= 0)
        {
            return;
        }

        SelectedWorkflow.Steps.Move(index, index - 1);
        SelectedWorkflow.RenumberSteps();
        Persist();
    }

    private void MoveStepDown(WorkflowStepItemViewModel step)
    {
        if (SelectedWorkflow is null)
        {
            return;
        }

        var index = SelectedWorkflow.Steps.IndexOf(step);
        if (index < 0 || index >= SelectedWorkflow.Steps.Count - 1)
        {
            return;
        }

        SelectedWorkflow.Steps.Move(index, index + 1);
        SelectedWorkflow.RenumberSteps();
        Persist();
    }

    private void RemoveStep(WorkflowStepItemViewModel step)
    {
        if (SelectedWorkflow is null)
        {
            return;
        }

        step.PropertyChanged -= OnStepChanged;
        SelectedWorkflow.Steps.Remove(step);
        SelectedWorkflow.RenumberSteps();
        RefreshValidation();
        Persist();
    }

    private void OnStepChanged(object? sender, PropertyChangedEventArgs args)
    {
        RefreshValidation();
        Persist();
    }

    private void OnWorkflowsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.OldItems is not null)
        {
            foreach (WorkflowItemViewModel workflow in args.OldItems)
            {
                workflow.PropertyChanged -= OnWorkflowPropertyChanged;
            }
        }

        if (args.NewItems is not null)
        {
            foreach (WorkflowItemViewModel workflow in args.NewItems)
            {
                workflow.PropertyChanged += OnWorkflowPropertyChanged;
            }
        }

        OnPropertyChanged(nameof(IsEmpty));
        Persist();
    }

    private void OnWorkflowPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        RefreshValidation();
        Persist();
    }

    private void OnAgentsChanged(object? sender, EventArgs args)
    {
            if (_uiDispatcher is null)
        {
                RefreshAgentChoices();
                RefreshValidation();
                return;
        }

            _ = _uiDispatcher.InvokeAsync(() =>
            {
                RefreshAgentChoices();
                RefreshValidation();
                return Task.CompletedTask;
            });
    }

    private void LoadWorkflows()
    {
        _isLoading = true;

        try
        {
            RefreshAgentChoices();
            Workflows.Clear();

            foreach (var definition in _store.Load())
            {
                var workflow = new WorkflowItemViewModel
                {
                    Id = definition.Id,
                    Name = definition.Name,
                    Description = definition.Description,
                };

                foreach (var step in definition.Steps)
                {
                    var row = new WorkflowStepItemViewModel(
                        step.Id,
                        AgentChoices,
                        step.AgentId,
                        step.Instruction,
                        MoveStepUp,
                        MoveStepDown,
                        RemoveStep);

                    row.PropertyChanged += OnStepChanged;
                    workflow.Steps.Add(row);
                }

                workflow.RenumberSteps();
                Workflows.Add(workflow);
            }

            SelectedWorkflow = Workflows.Count == 0 ? null : Workflows[0];
        }
        finally
        {
            _isLoading = false;
        }

        RefreshValidation();
    }

    private void RefreshAgentChoices()
    {
        var previous = AgentChoices.ToList();
        AgentChoices.Clear();

        foreach (var agent in _agents.Load())
        {
            AgentChoices.Add(AgentChoiceOption.FromAgent(agent));
        }

        // Keep the selection of the step rows stable even though the list instance is shared.
        if (previous.Count == AgentChoices.Count)
        {
            return;
        }
    }

    private void RefreshValidation()
    {
        ValidationIssues.Clear();

        if (SelectedWorkflow is { } workflow)
        {
            var knownIds = AgentChoices.Select(static option => option.Id).ToList();

            foreach (var issue in WorkflowValidator.Validate(workflow.ToModel(), knownIds))
            {
                ValidationIssues.Add(_localization.Get(issue.MessageKey, issue.Arguments));
            }
        }

        OnPropertyChanged(nameof(HasValidationIssues));
        OnPropertyChanged(nameof(CanRunSelected));
        RunWorkflowCommand.NotifyCanExecuteChanged();
    }

    private void RenderResults()
    {
        RunResults.Clear();

        foreach (var step in _lastResults)
        {
            RunResults.Add(new WorkflowResultItemViewModel(
                step,
                step.Index + 1,
                _localization["Workflows.Status." + step.Status],
                FormatDuration(step.Duration)));
        }
    }

    private string FormatDuration(TimeSpan duration) => duration.TotalSeconds < 1
        ? _localization.Get("Workflows.Duration.Milliseconds", (long)duration.TotalMilliseconds)
        : _localization.Get("Workflows.Duration.Seconds", duration.TotalSeconds.ToString("0.0"));

    private void Persist()
    {
        if (_isLoading)
        {
            return;
        }

        try
        {
            _store.Save([.. Workflows.Select(static workflow => workflow.ToModel())]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            RunStatus = _localization.Get("Workflows.SaveFailed", ex.Message);
        }
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(NewLabel));
        OnPropertyChanged(nameof(DeleteLabel));
        OnPropertyChanged(nameof(AddStepLabel));
        OnPropertyChanged(nameof(RunLabel));
        OnPropertyChanged(nameof(CancelLabel));
        OnPropertyChanged(nameof(RunInputLabel));
        OnPropertyChanged(nameof(NameLabel));
        OnPropertyChanged(nameof(DescriptionLabel));
        OnPropertyChanged(nameof(InstructionHint));
        OnPropertyChanged(nameof(ResultsLabel));

        RefreshValidation();
        RenderResults();
    }
}
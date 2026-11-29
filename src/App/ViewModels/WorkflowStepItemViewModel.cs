using System;
using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Workflows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One step row of the workflow editor: agent picker, instruction and the buttons that reorder or
/// remove the step. The commands belong to the row so the item template needs no parent lookup.
/// </summary>
public sealed partial class WorkflowStepItemViewModel : ObservableObject
{
    /// <summary>Creates a step row.</summary>
    /// <param name="id">Stable identifier of the step.</param>
    /// <param name="agents">Shared list of selectable agents.</param>
    /// <param name="agentId">Agent of the step.</param>
    /// <param name="instruction">Instruction of the step.</param>
    /// <param name="moveUp">Command that moves the step one position up.</param>
    /// <param name="moveDown">Command that moves the step one position down.</param>
    /// <param name="remove">Command that removes the step.</param>
    public WorkflowStepItemViewModel(
        string id,
        ObservableCollection<AgentChoiceOption> agents,
        string agentId,
        string instruction,
        Action<WorkflowStepItemViewModel> moveUp,
        Action<WorkflowStepItemViewModel> moveDown,
        Action<WorkflowStepItemViewModel> remove)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(moveUp);
        ArgumentNullException.ThrowIfNull(moveDown);
        ArgumentNullException.ThrowIfNull(remove);

        Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        Agents = agents;
        _agentId = agentId;
        _instruction = instruction;

        MoveUpCommand = new RelayCommand(() => moveUp(this));
        MoveDownCommand = new RelayCommand(() => moveDown(this));
        RemoveCommand = new RelayCommand(() => remove(this));
    }

    /// <summary>Gets the stable identifier of the step.</summary>
    public string Id { get; }

    /// <summary>Gets the shared list of selectable agents.</summary>
    public ObservableCollection<AgentChoiceOption> Agents { get; }

    /// <summary>Gets the command that moves the step up.</summary>
    public IRelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command that moves the step down.</summary>
    public IRelayCommand MoveDownCommand { get; }

    /// <summary>Gets the command that removes the step.</summary>
    public IRelayCommand RemoveCommand { get; }

    /// <summary>Gets or sets the number shown in front of the step.</summary>
    [ObservableProperty]
    private int _position = 1;

    /// <summary>Gets the selected agent, resolved from <see cref="AgentId"/>.</summary>
    public AgentChoiceOption? SelectedAgent
    {
        get
        {
            foreach (var option in Agents)
            {
                if (string.Equals(option.Id, AgentId, StringComparison.Ordinal))
                {
                    return option;
                }
            }

            return null;
        }

        set
        {
            if (value is not null && !string.Equals(value.Id, AgentId, StringComparison.Ordinal))
            {
                AgentId = value.Id;
                OnPropertyChanged();
            }
        }
    }

    private string _agentId;

    /// <summary>Gets or sets the identifier of the agent that runs the step.</summary>
    public string AgentId
    {
        get => _agentId;
        set
        {
            if (SetProperty(ref _agentId, value))
            {
                OnPropertyChanged(nameof(SelectedAgent));
            }
        }
    }

    [ObservableProperty]
    private string _instruction = string.Empty;

    /// <summary>Creates the persisted model of the step.</summary>
    /// <returns>The step definition.</returns>
    public WorkflowStep ToModel() => new()
    {
        Id = Id,
        AgentId = AgentId,
        Instruction = Instruction.Trim(),
    };
}
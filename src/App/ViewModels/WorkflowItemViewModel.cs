using System;
using System.Collections.ObjectModel;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Workflows;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Observable projection of a <see cref="WorkflowDefinition"/> for the workflow page.
/// </summary>
public sealed partial class WorkflowItemViewModel : ObservableObject
{
    /// <summary>Gets the stable identifier of the workflow.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets or sets the display name.</summary>
    [ObservableProperty]
    private string _name = string.Empty;

    /// <summary>Gets or sets the optional description.</summary>
    [ObservableProperty]
    private string? _description;

    /// <summary>Gets the steps in execution order.</summary>
    public ObservableCollection<WorkflowStepItemViewModel> Steps { get; } = [];

    /// <summary>Gets a value indicating whether the workflow has steps.</summary>
    public bool HasSteps => Steps.Count > 0;

    /// <summary>Creates the persisted model of the workflow.</summary>
    /// <returns>The workflow definition.</returns>
    public WorkflowDefinition ToModel() => new()
    {
        Id = Id,
        Name = Name.Trim(),
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
        Steps = [.. Steps.Select(static step => step.ToModel())],
    };

    /// <summary>Refreshes the position numbers after a structural change.</summary>
    public void RenumberSteps()
    {
        for (var index = 0; index < Steps.Count; index++)
        {
            Steps[index].Position = index + 1;
        }

        OnPropertyChanged(nameof(HasSteps));
    }
}
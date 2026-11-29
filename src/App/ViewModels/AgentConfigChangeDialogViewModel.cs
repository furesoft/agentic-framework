using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

public sealed partial class AgentConfigChangeDialogViewModel : ObservableObject
{
    public AgentConfigChangeDialogViewModel(
        AgentConfigChangeRequest request,
        ILocalizationService localization)
    {
        AgentName = request.AgentName;
        Title = localization["AgentSelfEdit.Title"];
        AgentLabel = localization["AgentSelfEdit.Agent"];
        ApplyLabel = localization["AgentSelfEdit.Apply"];
        RejectLabel = localization["AgentSelfEdit.Reject"];
        Changes = new ObservableCollection<AgentConfigFieldChange>(request.Changes);
    }

    public string AgentName { get; }
    public string Title { get; }
    public string AgentLabel { get; }
    public string ApplyLabel { get; }
    public string RejectLabel { get; }
    public ObservableCollection<AgentConfigFieldChange> Changes { get; }
}

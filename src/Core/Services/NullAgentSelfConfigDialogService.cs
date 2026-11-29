using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class NullAgentSelfConfigDialogService : IAgentSelfConfigDialogService
{
    public Task<AgentConfigChangeSelection> ShowAsync(
        AgentConfigChangeRequest request,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new AgentConfigChangeSelection(false));
}

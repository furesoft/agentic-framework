using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Permission dialog used by hosts without a user interface, for example tests or headless
/// scenarios. It reports "cancelled", so no approval ever changes.
/// </summary>
public sealed class NullPluginPermissionDialogService : IPluginPermissionDialogService
{
    /// <inheritdoc />
    /// <returns>Always <see langword="null"/>, which means the user cancelled.</returns>
    public Task<PluginPermissionSelection?> ShowAsync(
        PluginPermissionDialogRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.FromResult<PluginPermissionSelection?>(null);
    }
}

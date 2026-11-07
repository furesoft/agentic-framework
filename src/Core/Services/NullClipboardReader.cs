using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default clipboard reader for consumers without a UI. It never reports content, so
/// <c>{{clipboard}}</c> resolves to an empty string.
/// </summary>
public sealed class NullClipboardReader : IClipboardReader
{
    /// <inheritdoc />
    public Task<string?> ReadTextAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<string?>(null);
    }
}

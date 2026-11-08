using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// File picker used when no UI is attached, for example in tests or headless scenarios. Every
/// request reports "cancelled" so calling code takes its no-selection branch.
/// </summary>
public sealed class NullFilePickerService : IFilePickerService
{
    /// <inheritdoc />
    public Task<string?> PickOpenFileAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> PickOpenFilesAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>([]);

    /// <inheritdoc />
    public Task<string?> PickSaveFileAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        string suggestedFileName,
        CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    /// <inheritdoc />
    public Task<string?> PickFolderAsync(
        string title,
        string? startPath = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);
}

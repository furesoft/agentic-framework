using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Shows the operating system's file dialogs. Every member has to be called from the UI thread
/// because the dialogs are parented to the main window.
/// </summary>
public sealed class AvaloniaFilePickerService : IFilePickerService
{
    /// <inheritdoc />
    public async Task<string?> PickOpenFileAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken = default)
    {
        var storageProvider = GetStorageProvider();

        if (storageProvider is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = [CreateFileType(fileTypeName, patterns)],
        }).ConfigureAwait(true);

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    /// <inheritdoc />
    public async Task<string?> PickSaveFileAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        string suggestedFileName,
        CancellationToken cancellationToken = default)
    {
        var storageProvider = GetStorageProvider();

        if (storageProvider is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedFileName,
            DefaultExtension = ResolveDefaultExtension(patterns),
            FileTypeChoices = [CreateFileType(fileTypeName, patterns)],
        }).ConfigureAwait(true);

        return file?.TryGetLocalPath();
    }

    private static FilePickerFileType CreateFileType(string name, IReadOnlyList<string> patterns)
        => new(name) { Patterns = [.. patterns] };

    private static string ResolveDefaultExtension(IReadOnlyList<string> patterns)
        => patterns.Count == 0 ? string.Empty : Path.GetExtension(patterns[0]).TrimStart('.');

    private static IStorageProvider? GetStorageProvider()
        => Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow?.StorageProvider
            : null;
}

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
    public async Task<IReadOnlyList<string>> PickOpenFilesAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken = default)
    {
        var storageProvider = GetStorageProvider();

        if (storageProvider is null)
        {
            return [];
        }

        cancellationToken.ThrowIfCancellationRequested();

        var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = true,
            FileTypeFilter = [CreateFileType(fileTypeName, patterns)],
        }).ConfigureAwait(true);

        var paths = new List<string>(files.Count);

        foreach (var file in files)
        {
            var path = file.TryGetLocalPath();

            if (!string.IsNullOrWhiteSpace(path))
            {
                paths.Add(path);
            }
        }

        return paths;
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

    /// <inheritdoc />
    public async Task<string?> PickFolderAsync(
        string title,
        string? startPath = null,
        CancellationToken cancellationToken = default)
    {
        var storageProvider = GetStorageProvider();

        if (storageProvider is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var folders = await storageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            SuggestedStartLocation = await TryGetFolderAsync(storageProvider, startPath).ConfigureAwait(true),
        }).ConfigureAwait(true);

        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }

    private static async Task<IStorageFolder?> TryGetFolderAsync(
        IStorageProvider storageProvider,
        string? startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath) || !Directory.Exists(startPath))
        {
            return null;
        }

        try
        {
            return await storageProvider.TryGetFolderFromPathAsync(startPath).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is UriFormatException or ArgumentException)
        {
            // An unusable start folder must not stop the dialog from opening.
            return null;
        }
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

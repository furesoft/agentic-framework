using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Dateizugriff für Semantic Kernel – strikt auf ein Wurzelverzeichnis begrenzt.
/// Alle Pfade werden relativ zur Wurzel aufgelöst; Ausbrüche (<c>..</c>, absolute Pfade)
/// lösen eine <see cref="UnauthorizedAccessException"/> aus.
/// </summary>
public sealed class FileIOPlugin
{
    private readonly string _root;
    private readonly StringComparison _pathComparison;

    public FileIOPlugin(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _root = Path.GetFullPath(rootDirectory);
        _pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
    }

    /// <summary>Absolutes Wurzelverzeichnis, auf das alle Operationen begrenzt sind.</summary>
    public string RootDirectory => _root;

    /// <summary>Liest eine Textdatei (UTF-8).</summary>
    [KernelFunction("read_text")]
    [Description("Reads a UTF-8 text file and returns its content. The path must be relative to the plugin workspace root.")]
    public async Task<string> ReadTextAsync(
        [Description("Path relative to the workspace root, e.g. 'notes/todo.md'.")] string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"File not found: '{relativePath}'.", fullPath);
        }

        return await File.ReadAllTextAsync(fullPath, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Schreibt eine Textdatei (UTF-8) und legt fehlende Ordner an.</summary>
    [KernelFunction("write_text")]
    [Description("Writes UTF-8 text to a file, creating missing directories. The path must be relative to the plugin workspace root.")]
    public async Task<bool> WriteTextAsync(
        [Description("Path relative to the workspace root, e.g. 'notes/todo.md'.")] string relativePath,
        [Description("Complete text content to write.")] string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var fullPath = ResolvePath(relativePath);
        var directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(fullPath, content, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>Listet Einträge eines Ordners relativ zur Wurzel.</summary>
    [KernelFunction("list_files")]
    [Description("Lists files and directories relative to the plugin workspace root. Returns an empty list when the directory does not exist.")]
    public IReadOnlyList<string> ListFiles(
        [Description("Optional directory path relative to the workspace root; omit or use '.' for the root itself.")] string? relativePath = null)
    {
        var fullPath = ResolvePath(string.IsNullOrWhiteSpace(relativePath) ? "." : relativePath);

        if (!Directory.Exists(fullPath))
        {
            return [];
        }

        return Directory
            .EnumerateFileSystemEntries(fullPath)
            .Select(entry => Path.GetRelativePath(_root, entry))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Prüft, ob eine Datei oder ein Ordner existiert.</summary>
    [KernelFunction("path_exists")]
    [Description("Checks whether a file or directory exists inside the plugin workspace root.")]
    public bool PathExists(
        [Description("Path relative to the workspace root.")] string relativePath)
    {
        var fullPath = ResolvePath(relativePath);
        return File.Exists(fullPath) || Directory.Exists(fullPath);
    }

    /// <summary>Löscht eine Datei (Ordner werden nicht gelöscht).</summary>
    [KernelFunction("delete_file")]
    [Description("Deletes a single file inside the plugin workspace root. Directories are never deleted. Returns true when a file was removed.")]
    public bool DeleteFile(
        [Description("Path relative to the workspace root.")] string relativePath)
    {
        var fullPath = ResolvePath(relativePath);

        if (Directory.Exists(fullPath))
        {
            throw new UnauthorizedAccessException($"Refusing to delete directory '{relativePath}'; only files can be deleted.");
        }

        if (!File.Exists(fullPath))
        {
            return false;
        }

        File.Delete(fullPath);
        return true;
    }

    private string ResolvePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var candidate = Path.GetFullPath(Path.Combine(_root, relativePath));

        if (!IsInsideRoot(candidate))
        {
            throw new UnauthorizedAccessException(
                $"Path '{relativePath}' resolves outside the plugin workspace root.");
        }

        return candidate;
    }

    private bool IsInsideRoot(string fullPath)
    {
        if (fullPath.Equals(_root, _pathComparison))
        {
            return true;
        }

        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(rootWithSeparator, _pathComparison);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Reads candidate documents for the knowledge index. The reader only accepts text-like extensions
/// and rejects binary content, so a folder can be indexed without pulling in images or archives.
/// </summary>
public static class TextFileReader
{
    /// <summary>Largest file the indexer reads; bigger files are skipped instead of truncated.</summary>
    public const long MaxFileBytes = 2 * 1024 * 1024;

    /// <summary>Extensions the indexer treats as text.</summary>
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".txt", ".rst", ".adoc",
        ".json", ".yaml", ".yml", ".xml", ".csv", ".log",
        ".cs", ".xaml", ".axaml", ".ts", ".js", ".py", ".ps1", ".sh", ".sql", ".html", ".css",
    };

    /// <summary>Tells whether the indexer would read a file.</summary>
    /// <param name="path">File path to inspect.</param>
    /// <returns><see langword="true"/> for a supported text extension.</returns>
    public static bool IsSupported(string path)
        => !string.IsNullOrWhiteSpace(path)
           && SupportedExtensions.Contains(Path.GetExtension(path));

    /// <summary>Reads a file as text.</summary>
    /// <param name="path">File to read.</param>
    /// <param name="text">The decoded content when the method returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="false"/> when the file is too large, unreadable, binary or not UTF-8/Latin-1 text.
    /// </returns>
    public static bool TryRead(string path, out string text)
    {
        text = string.Empty;

        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length == 0 || info.Length > MaxFileBytes)
            {
                return false;
            }

            var bytes = File.ReadAllBytes(path);
            if (LooksBinary(bytes))
            {
                return false;
            }

            text = Decode(bytes);
            return !string.IsNullOrWhiteSpace(text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Rejects content with NUL bytes, which marks a binary file.</summary>
    /// <param name="bytes">Raw file content.</param>
    /// <returns><see langword="true"/> when the content looks binary.</returns>
    private static bool LooksBinary(byte[] bytes)
    {
        var limit = Math.Min(bytes.Length, 4096);

        for (var index = 0; index < limit; index++)
        {
            if (bytes[index] == 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Decodes UTF-8 strictly and falls back to Latin-1 for legacy files.</summary>
    /// <param name="bytes">Raw file content.</param>
    /// <returns>The decoded text.</returns>
    private static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }

        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }
}
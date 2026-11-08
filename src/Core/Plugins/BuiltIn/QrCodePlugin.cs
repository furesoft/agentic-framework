using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Reads the content of QR codes out of a picture the user sent or points at.
/// </summary>
/// <remarks>
/// A vision model sees the pixels of a code but almost never reads it - decoding is arithmetic on
/// the modules, not language. The tool therefore hands the decoded payload back as text, which also
/// makes the answer available to a model without vision at all. Two roots are searched: the
/// workspace and the folder the chat stores sent pictures in, because "the QR I just sent" lives
/// outside the workspace. A decoded payload is never executed: links, telephone numbers and access
/// data are described, so the user decides what happens next.
/// </remarks>
public sealed class QrCodePlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "QrCode";

    /// <summary>Maximum number of characters handed to the model; longer payloads are truncated.</summary>
    public const int MaxCharacters = BarcodeTextFormatter.MaxCharacters;

    /// <summary>Pictures larger than this are not read; a code is unreadable long before that.</summary>
    public const long MaxImageBytes = 20 * 1024 * 1024;

    private const string DefaultNotSupported = "This host cannot read QR codes.";
    private const string DefaultNotFound = "No file found at that path.";
    private const string DefaultNotAnImage = "That file is not a picture this tool can read. Supported: png, jpg, jpeg, bmp, gif, tif, tiff, webp.";
    private const string DefaultNoCode = "No QR code was found on the picture.";
    private const string DefaultFailed = "The picture could not be decoded.";

    private readonly string _root;
    private readonly string? _attachmentRoot;
    private readonly StringComparison _pathComparison;
    private readonly IBarcodeService? _barcode;
    private readonly ILocalizationService? _localization;
    private readonly BarcodeTextFormatter _formatter;

    /// <summary>Initializes a new instance of the <see cref="QrCodePlugin"/> class.</summary>
    /// <param name="rootDirectory">Workspace root the file function is limited to.</param>
    /// <param name="barcode">Decoder; optional, a null value yields a localized hint.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    /// <param name="attachmentDirectory">
    /// Folder of the pictures sent to the chat; optional, it is searched after the workspace so the
    /// user can point the tool at a picture they just attached.
    /// </param>
    public QrCodePlugin(
        string rootDirectory,
        IBarcodeService? barcode = null,
        ILocalizationService? localization = null,
        string? attachmentDirectory = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _root = Path.GetFullPath(rootDirectory);
        _attachmentRoot = string.IsNullOrWhiteSpace(attachmentDirectory)
            ? null
            : Path.GetFullPath(attachmentDirectory);
        _pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        _barcode = barcode;
        _localization = localization;
        _formatter = new BarcodeTextFormatter(localization);
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.FileSystem;

    /// <summary>Reads the content of the QR codes on a picture.</summary>
    /// <param name="relativePath">Path of the picture relative to the workspace or the attachment folder.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The decoded content, or a localized hint when there is none.</returns>
    [KernelFunction("read_qr_code")]
    [Description("Decodes the QR codes on a picture and returns their content as text, including the kind of data (link, WLAN access, contact, e-mail, telephone, SMS, position, one-time password). Use it when the user sends or mentions a QR code, a barcode or a screenshot with a code, because a model cannot read the modules of a code from the pixels.")]
    public async Task<string> ReadQrCodeAsync(
        [Description("Path of the picture relative to the workspace root or to the attachment folder, e.g. 'qr.png'.")] string relativePath,
        CancellationToken cancellationToken = default)
    {
        if (_barcode is null || !_barcode.IsSupported)
        {
            return Text("Plugin.BuiltIn.QrCode.NotSupported", DefaultNotSupported);
        }

        var fullPath = ResolvePath(relativePath);

        if (fullPath is null || !File.Exists(fullPath))
        {
            return Text("Plugin.BuiltIn.QrCode.NotFound", DefaultNotFound);
        }

        if (ResolveImageMimeType(fullPath) is null)
        {
            return Text("Plugin.BuiltIn.QrCode.NotAnImage", DefaultNotAnImage);
        }

        if (new FileInfo(fullPath).Length > MaxImageBytes)
        {
            return _localization?.Get("Plugin.BuiltIn.QrCode.ImageTooLarge", MaxImageBytes / (1024 * 1024))
                ?? $"The picture is larger than {MaxImageBytes / (1024 * 1024)} MB and was not read.";
        }

        byte[] data;

        try
        {
            data = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Text("Plugin.BuiltIn.QrCode.NotFound", DefaultNotFound);
        }

        return await DecodeAsync(data, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Decodes a picture and renders the payloads as text.</summary>
    /// <param name="data">Encoded picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The rendered payloads or a localized hint.</returns>
    public async Task<string> DecodeAsync(byte[] data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (_barcode is null || !_barcode.IsSupported)
        {
            return Text("Plugin.BuiltIn.QrCode.NotSupported", DefaultNotSupported);
        }

        IReadOnlyList<string> payloads;

        try
        {
            payloads = await _barcode.ReadAsync(data, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Text("Plugin.BuiltIn.QrCode.Failed", DefaultFailed);
        }

        return _formatter.Format(payloads) ?? Text("Plugin.BuiltIn.QrCode.NoCode", DefaultNoCode);
    }

    private string Text(string key, string fallback)
    {
        var value = _localization?.Get(key);

        return string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal)
            ? fallback
            : value;
    }

    /// <summary>Resolves a path against the workspace and the attachment folder.</summary>
    /// <param name="relativePath">Path as the model wrote it.</param>
    /// <returns>The full path, or <see langword="null"/> when it escapes both roots.</returns>
    private string? ResolvePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        // The workspace root is searched first but an attachment is allowed to win: a name that exists
        // below a later root must not be shadowed by a missing file in an earlier one.
        string? fallback = null;

        foreach (var root in Roots())
        {
            var candidate = Path.GetFullPath(Path.Combine(root, relativePath));

            if (!IsInside(root, candidate))
            {
                continue;
            }

            if (File.Exists(candidate))
            {
                return candidate;
            }

            fallback ??= candidate;
        }

        return fallback;
    }

    private IEnumerable<string> Roots()
    {
        yield return _root;

        if (_attachmentRoot is not null)
        {
            yield return _attachmentRoot;
        }
    }

    private bool IsInside(string root, string fullPath)
    {
        if (fullPath.Equals(root, _pathComparison))
        {
            return true;
        }

        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(rootWithSeparator, _pathComparison);
    }

    private static string? ResolveImageMimeType(string fullPath) => Path
        .GetExtension(fullPath)
        .ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".tif" or ".tiff" => "image/tiff",
        _ => null,
    };
}

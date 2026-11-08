using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Reads text out of pictures with the optical character recognition of Windows.
/// </summary>
/// <remarks>
/// The engine ships with the operating system, so no package and no model download is needed - but
/// it only recognizes a language for which a language pack is installed. English is always present;
/// a German scan needs the German OCR feature of Windows, and without it the result simply stays
/// empty, which every caller treats as "no text".
/// <para>
/// The recognized text keeps the line breaks of the picture, because a table or an invoice loses
/// its meaning without them.
/// </para>
/// </remarks>
public sealed class WindowsOcrService : IOcrService
{
    private const int MinBuild = 17763;

    private readonly Lazy<bool> _supported = new(ProbeSupport);

    /// <inheritdoc />
    public bool IsSupported => _supported.Value;

    /// <inheritdoc />
    public async Task<string?> RecognizeAsync(
        byte[] imageData,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(imageData);

        if (imageData.Length == 0 || !IsSupported)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var engine = CreateEngine();

        if (engine is null)
        {
            return null;
        }

        using var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream))
        {
            writer.WriteBytes(imageData);
            await writer.StoreAsync().AsTask(cancellationToken).ConfigureAwait(false);
            writer.DetachStream();
        }

        stream.Seek(0);

        var decoder = await BitmapDecoder
            .CreateAsync(stream)
            .AsTask(cancellationToken)
            .ConfigureAwait(false);

        using var bitmap = await decoder
            .GetSoftwareBitmapAsync()
            .AsTask(cancellationToken)
            .ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        var result = await engine
            .RecognizeAsync(bitmap)
            .AsTask(cancellationToken)
            .ConfigureAwait(false);

        if (result is null)
        {
            return null;
        }

        var text = string.Join(
            Environment.NewLine,
            result.Lines.Select(static line => line.Text));

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    /// <summary>
    /// Probes the engine once per process; a missing language pack must not throw on every picture.
    /// </summary>
    /// <returns><see langword="true"/> when at least one recognizer language is installed.</returns>
    private static bool ProbeSupport()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, MinBuild))
        {
            return false;
        }

        try
        {
            return OcrEngine.AvailableRecognizerLanguages.Count > 0;
        }
        catch (Exception)
        {
            // A missing or broken projection must degrade to "no OCR", never crash a chat request.
            return false;
        }
    }

    /// <summary>
    /// Picks an engine: first the languages of the user profile, then any installed language.
    /// </summary>
    /// <returns>The engine, or <see langword="null"/> when none can be created.</returns>
    private static OcrEngine? CreateEngine()
    {
        try
        {
            var fromProfile = OcrEngine.TryCreateFromUserProfileLanguages();

            if (fromProfile is not null)
            {
                return fromProfile;
            }

            foreach (var language in OcrEngine.AvailableRecognizerLanguages)
            {
                var engine = OcrEngine.TryCreateFromLanguage(language);

                if (engine is not null)
                {
                    return engine;
                }
            }
        }
        catch (Exception)
        {
            // Same reasoning as in ProbeSupport: recognition is a bonus, never a hard dependency.
            return null;
        }

        return null;
    }
}

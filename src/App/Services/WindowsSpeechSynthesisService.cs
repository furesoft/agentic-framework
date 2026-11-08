using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;
using Windows.Storage.Streams;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Reads text out loud with the speech synthesis of Windows.
/// </summary>
/// <remarks>
/// The engine is part of the Windows SDK projection that the app targets
/// (<c>net10.0-windows10.0.19041.0</c>), so this needs no additional NuGet package — the same
/// reasoning that made <see cref="WindowsOcrService"/> package free.
/// <para>
/// A machine without installed voices is a normal case, not an error: <see cref="IsAvailable"/>
/// probes once and answers <see langword="false"/>, and every member degrades to a no-op. Playback
/// runs through a <see cref="MediaPlayer"/> on the thread pool, so the chat keeps streaming while an
/// answer is spoken.
/// </para>
/// </remarks>
public sealed class WindowsSpeechSynthesisService : ISpeechSynthesisService, IDisposable
{
    private readonly ILogger<WindowsSpeechSynthesisService>? _logger;
    private readonly Lazy<bool> _available;
    private readonly SemaphoreSlim _playbackGate = new(1, 1);
    private MediaPlayer? _player;
    private TaskCompletionSource<bool>? _playbackEnd;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="WindowsSpeechSynthesisService"/> class.</summary>
    /// <param name="logger">Optional logger.</param>
    public WindowsSpeechSynthesisService(ILogger<WindowsSpeechSynthesisService>? logger = null)
    {
        _logger = logger;
        _available = new Lazy<bool>(ProbeVoices, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <inheritdoc />
    public bool IsAvailable
    {
        get
        {
            try
            {
                return !_disposed && _available.Value;
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Speech synthesis probe failed.");
                return false;
            }
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<SpeechVoice>> GetVoicesAsync(CancellationToken cancellationToken = default)
    {
        if (!IsAvailable || cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult<IReadOnlyList<SpeechVoice>>([]);
        }

        try
        {
            var culture = CultureInfo.CurrentUICulture;
            var language = culture.TwoLetterISOLanguageName;

            var voices = SpeechSynthesizer.AllVoices
                .Select(voice => new SpeechVoice(
                    voice.Id,
                    voice.DisplayName,
                    voice.Language,
                    voice.Gender.ToString()))
                .OrderByDescending(voice => MatchesLanguage(voice, culture.Name, language))
                .ThenBy(voice => voice.Label, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();

            return Task.FromResult<IReadOnlyList<SpeechVoice>>(voices);
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "Listing speech voices failed.");
            return Task.FromResult<IReadOnlyList<SpeechVoice>>([]);
        }
    }

    /// <inheritdoc />
    public async Task SpeakAsync(
        string text,
        SpeechSynthesisOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text) || !IsAvailable)
        {
            return;
        }

        var settings = (options ?? SpeechSynthesisOptions.Default).Normalize();

        // A new utterance always wins: never let two answers talk at the same time.
        await StopAsync().ConfigureAwait(false);

        await _playbackGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _playbackEnd = completion;

            var stream = await SynthesizeAsync(text, settings, cancellationToken).ConfigureAwait(false);
            if (stream is null)
            {
                _playbackEnd = null;
                return;
            }

            try
            {
                var player = _player ??= CreatePlayer();
                player.Volume = settings.Volume;
                player.Source = MediaSource.CreateFromStream(stream, "audio/wav");

                using var registration = cancellationToken.Register(() =>
                {
                    try
                    {
                        player.Pause();
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogDebug(ex, "Stopping playback failed.");
                    }

                    completion.TrySetResult(false);
                });

                player.Play();

                // Fallback guard: MediaEnded is not raised when the sink is unavailable (no output
                // device); the callback then keeps the caller from waiting forever.
                using var timeout = new CancellationTokenSource(EstimateDuration(text));
                using var timeoutRegistration = timeout.Token.Register(() => completion.TrySetResult(false));

                await completion.Task.ConfigureAwait(false);
            }
            finally
            {
                stream.Dispose();
                _playbackEnd = null;
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped by the caller - not an error.
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Speaking an answer failed.");
        }
        finally
        {
            _playbackGate.Release();
        }
    }

    /// <inheritdoc />
    public Task StopAsync()
    {
        try
        {
            _player?.Pause();
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "Stopping playback failed.");
        }

        _playbackEnd?.TrySetResult(false);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _playbackEnd?.TrySetResult(false);

        try
        {
            _player?.Dispose();
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "Disposing the media player failed.");
        }

        _player = null;
        _playbackGate.Dispose();
    }

    private async Task<InMemoryRandomAccessStream?> SynthesizeAsync(
        string text,
        SpeechSynthesisOptions options,
        CancellationToken cancellationToken)
    {
        SpeechSynthesisStream? speech = null;
        try
        {
            speech = await Task.Run(
                async () =>
                {
                    using var synthesizer = CreateSynthesizer(options);
                    return await synthesizer.SynthesizeTextToStreamAsync(text);
                },
                cancellationToken).ConfigureAwait(false);

            var buffer = new InMemoryRandomAccessStream();
            await RandomAccessStream.CopyAsync(speech, buffer).AsTask(cancellationToken).ConfigureAwait(false);
            buffer.Seek(0);

            return buffer;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Synthesizing speech failed.");
            return null;
        }
        finally
        {
            speech?.Dispose();
        }
    }

    private static SpeechSynthesizer CreateSynthesizer(SpeechSynthesisOptions options)
    {
        var synthesizer = new SpeechSynthesizer();

        if (!string.IsNullOrWhiteSpace(options.VoiceId))
        {
            var voice = SpeechSynthesizer.AllVoices
                .FirstOrDefault(candidate => string.Equals(candidate.Id, options.VoiceId, StringComparison.Ordinal));

            if (voice is not null)
            {
                synthesizer.Voice = voice;
            }
        }

        // Volume is applied by the player, so the generated stream keeps full amplitude.
        synthesizer.Options.AudioVolume = 1.0;
        synthesizer.Options.SpeakingRate = options.Rate;
        return synthesizer;
    }

    private MediaPlayer CreatePlayer()
    {
        var player = new MediaPlayer
        {
            AutoPlay = false,
        };

        player.MediaEnded += (_, _) => _playbackEnd?.TrySetResult(true);
        player.MediaFailed += (_, args) =>
        {
            _logger?.LogDebug(args.ErrorMessage, "Speaking an answer failed in the media player.");
            _playbackEnd?.TrySetResult(false);
        };

        return player;
    }

    private static bool ProbeVoices()
    {
        foreach (var _ in SpeechSynthesizer.AllVoices)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Guesses how long a text takes to speak, used only as a safety net for the playback wait.
    /// </summary>
    private static TimeSpan EstimateDuration(string text)
        => TimeSpan.FromSeconds(10 + (text.Length / 10.0));

    private static bool MatchesLanguage(SpeechVoice voice, string cultureName, string language)
    {
        if (string.IsNullOrWhiteSpace(voice.Culture))
        {
            return false;
        }

        return voice.Culture.Equals(cultureName, StringComparison.OrdinalIgnoreCase)
            || voice.Culture.StartsWith(language + "-", StringComparison.OrdinalIgnoreCase);
    }
}

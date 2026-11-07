using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Read-through wrapper around a server-sent-events response that also hands the reasoning of a
/// thinking model to a sink.
/// </summary>
/// <remarks>
/// The bytes read are passed on unchanged — the connector still parses the very same stream. The
/// wrapper only looks at the lines on the way, so reasoning appears before the answer text does
/// (thinking models send it first) without the connector knowing about it at all.
/// <para>
/// A sink that throws never breaks the answer: its exception is swallowed, the response continues.
/// Lines longer than the internal buffer are ignored rather than parsed half-way.
/// </para>
/// </remarks>
public sealed class ReasoningCapturingStream : Stream
{
    private const string DataPrefix = "data:";

    private readonly Stream _inner;
    private readonly Action<string> _sink;
    private readonly byte[] _lineBuffer = new byte[8192];

    private int _lineLength;
    private bool _lineOverflow;

    /// <summary>Initializes a new instance of the <see cref="ReasoningCapturingStream"/> class.</summary>
    /// <param name="inner">The response stream of the connector.</param>
    /// <param name="sink">Receives every reasoning fragment in the order it arrives.</param>
    public ReasoningCapturingStream(Stream inner, Action<string> sink)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(sink);

        _inner = inner;
        _sink = sink;
    }

    /// <inheritdoc />
    public override bool CanRead => _inner.CanRead;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        var read = _inner.Read(buffer, offset, count);

        if (read > 0)
        {
            Scan(new ReadOnlySpan<byte>(buffer, offset, read));
        }

        return read;
    }

    /// <inheritdoc />
    public override int Read(Span<byte> buffer)
    {
        var read = _inner.Read(buffer);

        if (read > 0)
        {
            Scan(buffer[..read]);
        }

        return read;
    }

    /// <inheritdoc />
    public override async ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default)
    {
        var read = await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);

        if (read > 0)
        {
            Scan(buffer.Span[..read]);
        }

        return read;
    }

    /// <inheritdoc />
    public override void Flush() => _inner.Flush();

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        await _inner.DisposeAsync().ConfigureAwait(false);
        await base.DisposeAsync().ConfigureAwait(false);
    }

    private void Scan(ReadOnlySpan<byte> data)
    {
        foreach (var value in data)
        {
            if (value == (byte)'\n')
            {
                ProcessLine();
                _lineLength = 0;
                _lineOverflow = false;
                continue;
            }

            if (_lineLength < _lineBuffer.Length)
            {
                _lineBuffer[_lineLength++] = value;
            }
            else
            {
                // A truncated line would only ever fail to parse; mark it so it is skipped.
                _lineOverflow = true;
            }
        }
    }

    private void ProcessLine()
    {
        if (_lineLength == 0 || _lineOverflow)
        {
            return;
        }

        var line = Encoding.UTF8.GetString(_lineBuffer, 0, _lineLength).TrimEnd('\r');

        if (!line.StartsWith(DataPrefix, StringComparison.Ordinal))
        {
            return;
        }

        var payload = line.AsSpan(DataPrefix.Length).Trim();

        if (payload.Length == 0 || payload.SequenceEqual("[DONE]"))
        {
            return;
        }

        var reasoning = ExtractReasoning(payload);

        if (!string.IsNullOrEmpty(reasoning))
        {
            Emit(reasoning!);
        }
    }

    /// <summary>
    /// Reads <c>choices[0].delta.reasoning_content</c>. The field is not part of the OpenAI
    /// schema the connector deserializes, but LM Studio and most thinking servers send it.
    /// </summary>
    private static string? ExtractReasoning(ReadOnlySpan<char> payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload.ToString());

            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var choice in choices.EnumerateArray())
            {
                if (!choice.TryGetProperty("delta", out var delta) ||
                    delta.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (delta.TryGetProperty("reasoning_content", out var reasoning) &&
                    reasoning.ValueKind == JsonValueKind.String)
                {
                    return reasoning.GetString();
                }

                // Older/variant servers name the field without the suffix.
                if (delta.TryGetProperty("reasoning", out var shortReasoning) &&
                    shortReasoning.ValueKind == JsonValueKind.String)
                {
                    return shortReasoning.GetString();
                }
            }

            return null;
        }
        catch (JsonException)
        {
            // A chunk that is not JSON (keep-alive comment, error frame) carries no reasoning.
            return null;
        }
    }

    private void Emit(string fragment)
    {
        try
        {
            _sink(fragment);
        }
        catch (Exception)
        {
            // The sink feeds the UI; a failure there must never abort the answer stream.
        }
    }
}

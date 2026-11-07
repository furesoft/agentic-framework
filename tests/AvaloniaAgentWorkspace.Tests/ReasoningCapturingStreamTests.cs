using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The reasoning tap parses the raw server-sent-events body the connector never shows us. The
/// tests pin the two properties the chat relies on: reasoning reaches the sink in order, and the
/// answer stream itself is passed through byte for byte.
/// </summary>
public sealed class ReasoningCapturingStreamTests
{
    private const string ReasoningDelta =
        "data: {\"choices\":[{\"delta\":{\"role\":\"assistant\",\"reasoning_content\":\"Denk\"}}]}\n\n";

    private const string ReasoningDeltaTwo =
        "data: {\"choices\":[{\"delta\":{\"reasoning_content\":\" nach\"}}]}\n\n";

    private const string ContentDelta =
        "data: {\"choices\":[{\"delta\":{\"content\":\"Hallo\"}}]}\n\n";

    [Fact]
    public async Task Read_EmitsReasoningFragmentsInOrder()
    {
        var payload = ReasoningDelta + ReasoningDeltaTwo + ContentDelta + "data: [DONE]\n\n";
        var fragments = new List<string>();

        var bytes = await DrainAsync(payload, fragments, chunkSize: 4096);

        Assert.Equal(new[] { "Denk", " nach" }, fragments);
        Assert.Equal(Encoding.UTF8.GetByteCount(payload), bytes);
    }

    [Fact]
    public async Task Read_EmitsReasoningWhenDeltasSplitAcrossReadBoundaries()
    {
        var payload = ReasoningDelta + ReasoningDeltaTwo;
        var fragments = new List<string>();

        // Three bytes at a time cuts through every line, event and JSON token.
        await DrainAsync(payload, fragments, chunkSize: 3);

        Assert.Equal(new[] { "Denk", " nach" }, fragments);
    }

    [Fact]
    public async Task Read_IgnoresChunksWithoutReasoning()
    {
        var payload = ContentDelta + ContentDelta + "data: [DONE]\n\n";
        var fragments = new List<string>();

        await DrainAsync(payload, fragments, chunkSize: 64);

        Assert.Empty(fragments);
    }

    [Fact]
    public async Task Read_IgnoresMalformedJsonWithoutThrowing()
    {
        var payload = "data: {das ist kein json\n\n" + ReasoningDelta;
        var fragments = new List<string>();

        await DrainAsync(payload, fragments, chunkSize: 16);

        Assert.Equal(new[] { "Denk" }, fragments);
    }

    [Fact]
    public async Task Read_IgnoresNonDataLinesAndEmptyPayloads()
    {
        var payload = ": keep-alive\n\n" +
                      "event: message\n" +
                      "data:\n\n" +
                      "data: \n\n" +
                      ReasoningDelta;
        var fragments = new List<string>();

        await DrainAsync(payload, fragments, chunkSize: 8);

        Assert.Equal(new[] { "Denk" }, fragments);
    }

    [Fact]
    public async Task Read_AcceptsVariantReasoningFieldName()
    {
        var payload = "data: {\"choices\":[{\"delta\":{\"reasoning\":\"Alt\"}}]}\n\n";
        var fragments = new List<string>();

        await DrainAsync(payload, fragments, chunkSize: 4096);

        Assert.Equal(new[] { "Alt" }, fragments);
    }

    [Fact]
    public async Task Read_PassesBytesThroughUnchanged()
    {
        var payload = ReasoningDelta + ContentDelta;
        var expected = Encoding.UTF8.GetBytes(payload);
        using var stream = new ReasoningCapturingStream(
            new MemoryStream(expected, writable: false),
            _ => { });
        using var buffer = new MemoryStream();

        await stream.CopyToAsync(buffer);

        Assert.Equal(expected, buffer.ToArray());
    }

    [Fact]
    public async Task Read_SwallowsSinkExceptionsAndKeepsTheStream()
    {
        var payload = ReasoningDelta + ContentDelta;
        var expected = Encoding.UTF8.GetBytes(payload);
        using var stream = new ReasoningCapturingStream(
            new MemoryStream(expected, writable: false),
            _ => throw new InvalidOperationException("UI kaputt"));
        using var buffer = new MemoryStream();

        await stream.CopyToAsync(buffer);

        Assert.Equal(expected, buffer.ToArray());
    }

    [Fact]
    public void Constructor_RejectsNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new ReasoningCapturingStream(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(
            () => new ReasoningCapturingStream(new MemoryStream(), null!));
    }

    [Fact]
    public async Task Scope_DeliversSinkToTheCurrentFlowAndRestoresIt()
    {
        var outer = new List<string>();
        var inner = new List<string>();

        using (ReasoningSinkScope.Begin(outer.Add))
        {
            using (ReasoningSinkScope.Begin(inner.Add))
            {
                ReasoningSinkScope.Current!("innen");
            }

            ReasoningSinkScope.Current!("außen");
        }

        Assert.Null(ReasoningSinkScope.Current);
        Assert.Equal(new[] { "innen" }, inner);
        Assert.Equal(new[] { "außen" }, outer);
    }

    /// <summary>Reads the payload in small chunks so line state spans read boundaries.</summary>
    private static async Task<int> DrainAsync(string payload, List<string> fragments, int chunkSize)
    {
        var bytes = Encoding.UTF8.GetBytes(payload);
        using var stream = new ReasoningCapturingStream(
            new MemoryStream(bytes, writable: false),
            fragments.Add);
        var buffer = new byte[chunkSize];

        var total = 0;
        int read;
        while ((read = await stream.ReadAsync(
                   buffer.AsMemory(0, chunkSize),
                   CancellationToken.None)) > 0)
        {
            total += read;
        }

        return total;
    }
}

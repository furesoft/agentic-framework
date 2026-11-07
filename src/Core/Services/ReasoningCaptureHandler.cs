using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Transport-layer tap that forwards the reasoning of a thinking model to the sink of the
/// running chat stream.
/// </summary>
/// <remarks>
/// Semantic Kernel 1.82 parses only <c>chunk.Content</c>; the <c>reasoning_content</c> deltas that
/// LM Studio and other thinking servers send are dropped by the connector's deserializer (the
/// <c>StreamingReasoningContent</c> type exists in the abstractions, but this connector never
/// produces it). Rather than re-implementing the protocol, the response body is wrapped in
/// <see cref="ReasoningCapturingStream"/>, which reads the same bytes the connector reads and
/// reports the reasoning it finds.
/// <para>
/// A handler only runs when a sink is registered, so non-streaming calls
/// (<see cref="ISemanticKernelService.SendAsync"/>, connection test) pass through untouched.
/// </para>
/// </remarks>
public sealed class ReasoningCaptureHandler : DelegatingHandler
{
    /// <summary>Initializes a new instance of the <see cref="ReasoningCaptureHandler"/> class.</summary>
    public ReasoningCaptureHandler()
        : base(new HttpClientHandler())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReasoningCaptureHandler"/> class.</summary>
    /// <param name="innerHandler">The handler that performs the request.</param>
    public ReasoningCaptureHandler(HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var sink = ReasoningSinkScope.Current;

        if (sink is null || response.Content is null)
        {
            return response;
        }

        var innerStream = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);

        var content = new StreamContent(new ReasoningCapturingStream(innerStream, sink));

        foreach (var header in response.Content.Headers)
        {
            // The length of the original body no longer describes the wrapped one.
            if (string.Equals(header.Key, "Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        response.Content = content;

        return response;
    }
}

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Outcome of a reachability check against the configured LLM endpoint. The value is only used
/// when the check failed and lets the UI name the actual problem instead of a generic error.
/// </summary>
public enum LlmConnectionFailureKind
{
    /// <summary>The check succeeded; there is nothing to report.</summary>
    None = 0,

    /// <summary>No answer at all: DNS, refused connection, broken host or a malformed endpoint.</summary>
    NotReachable,

    /// <summary>The endpoint answered too late; nothing was received before the deadline.</summary>
    Timeout,

    /// <summary>The endpoint answered <c>401</c> or <c>403</c> — the API key is missing or wrong.</summary>
    Unauthorized,

    /// <summary>The endpoint answered <c>404</c> — the URL does not carry the expected API path.</summary>
    NotFound,

    /// <summary>Anything else (5xx, unexpected status, unreadable body).</summary>
    Unexpected,
}

/// <summary>
/// Result of <c>ILlmConnectionProbe.ProbeAsync</c>. <see cref="IsReachable"/> is the single
/// decision the chat page depends on; the remaining fields exist for the message shown to the user.
/// </summary>
/// <param name="IsReachable">Whether the endpoint accepted a request.</param>
/// <param name="Failure">Kind of failure, <see cref="LlmConnectionFailureKind.None"/> on success.</param>
/// <param name="StatusCode">HTTP status the endpoint returned, when it answered at all.</param>
/// <param name="Detail">Short technical detail (exception message) kept out of normal messages.</param>
/// <param name="Endpoint">The address that was probed, so a message can name it.</param>
public sealed record LlmConnectionResult(
    bool IsReachable,
    LlmConnectionFailureKind Failure,
    int? StatusCode = null,
    string? Detail = null,
    string? Endpoint = null)
{
    /// <summary>Gets the result of a successful check.</summary>
    public static LlmConnectionResult Reachable { get; } = new(true, LlmConnectionFailureKind.None);

    /// <summary>Creates a failed result.</summary>
    /// <param name="failure">Kind of failure; must not be <see cref="LlmConnectionFailureKind.None"/>.</param>
    /// <param name="statusCode">HTTP status, when the endpoint answered.</param>
    /// <param name="detail">Short technical detail.</param>
    /// <param name="endpoint">The address that was probed.</param>
    /// <returns>The failed result.</returns>
    public static LlmConnectionResult Failed(
        LlmConnectionFailureKind failure,
        int? statusCode = null,
        string? detail = null,
        string? endpoint = null)
        => new(false, failure, statusCode, detail, endpoint);
}

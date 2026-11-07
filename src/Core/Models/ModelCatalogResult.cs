using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Outcome of one model listing request. A failure is reported here instead of being thrown,
/// because an unavailable provider must never block the application: the settings page simply
/// shows no suggestions and the user keeps typing the id by hand.
/// </summary>
/// <param name="IsSuccess">
/// <see langword="true"/> when the provider answered with a parseable listing. Note that a
/// successful, empty listing is legitimate (LM Studio with no downloaded model).
/// </param>
/// <param name="Models">The reported models, deduplicated and sorted by id.</param>
/// <param name="Failure">Classification of the failure; <see cref="LlmConnectionFailureKind.None"/> on success.</param>
/// <param name="Detail">Short technical explanation for logs and diagnostics, never thrown at the user.</param>
/// <param name="Endpoint">The requested address, so a message can name what was tried.</param>
public sealed record ModelCatalogResult(
    bool IsSuccess,
    IReadOnlyList<ModelCatalogEntry> Models,
    LlmConnectionFailureKind Failure = LlmConnectionFailureKind.None,
    string? Detail = null,
    string? Endpoint = null)
{
    /// <summary>Gets a value indicating whether the provider answered but reported no model.</summary>
    public bool IsEmpty => IsSuccess && Models.Count == 0;

    /// <summary>Creates a successful result.</summary>
    /// <param name="models">Models reported by the provider.</param>
    /// <param name="endpoint">The requested address.</param>
    /// <returns>A result the caller can bind directly.</returns>
    public static ModelCatalogResult Success(
        IReadOnlyList<ModelCatalogEntry> models,
        string? endpoint = null)
        => new(true, models, LlmConnectionFailureKind.None, Detail: null, Endpoint: endpoint);

    /// <summary>Creates a failed result with an empty model list.</summary>
    /// <param name="failure">Classification of the failure.</param>
    /// <param name="detail">Short technical explanation.</param>
    /// <param name="endpoint">The requested address.</param>
    /// <returns>A result that reports the failure without throwing.</returns>
    public static ModelCatalogResult Failed(
        LlmConnectionFailureKind failure,
        string? detail = null,
        string? endpoint = null)
        => new(false, [], failure, detail, endpoint);
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Finds the model providers that run on this machine by asking the well-known local endpoints for
/// their model listing. The checks run in parallel and share one short deadline, so the settings
/// page learns about a running LM Studio or Ollama within about a second and never waits on a
/// server that is not there.
/// </summary>
/// <remarks>
/// The model listing is used as the probe because it is the same request the settings page already
/// sends: it answers without loading a model, costs no tokens and reports the model ids as a side
/// effect. Only local kinds are checked — a cloud provider is never contacted without a key.
/// </remarks>
public sealed class LocalProviderDiscoveryService : ILocalProviderDiscoveryService
{
    /// <summary>
    /// Deadline for a whole discovery run. A refused connection fails immediately, so this only
    /// caps a server that accepts the connection but never answers.
    /// </summary>
    public static readonly TimeSpan DefaultDiscoveryTimeout = TimeSpan.FromSeconds(2);

    private readonly IModelCatalogService _catalog;
    private readonly ILogger<LocalProviderDiscoveryService>? _logger;
    private readonly TimeSpan _discoveryTimeout;
    private readonly IReadOnlyList<ModelProviderDescriptor> _candidates;

    /// <summary>Initializes a new instance of the <see cref="LocalProviderDiscoveryService"/> class.</summary>
    /// <param name="catalog">Service used to ask a candidate endpoint for its models.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="discoveryTimeout">Optional deadline override.</param>
    public LocalProviderDiscoveryService(
        IModelCatalogService catalog,
        ILogger<LocalProviderDiscoveryService>? logger = null,
        TimeSpan? discoveryTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        _catalog = catalog;
        _logger = logger;
        _discoveryTimeout = discoveryTimeout ?? DefaultDiscoveryTimeout;

        // Only providers that run locally are probed; the list comes from the descriptors so a
        // future local kind is picked up without touching this class.
        _candidates = ModelProviderDefaults.All.Where(static descriptor => descriptor.IsLocal).ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyList<ModelProviderDescriptor> Candidates => _candidates;

    /// <inheritdoc />
    public async Task<IReadOnlyList<LocalProviderSuggestion>> DiscoverAsync(
        CancellationToken cancellationToken = default)
    {
        if (_candidates.Count == 0)
        {
            return [];
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_discoveryTimeout);

        // All candidates are checked at once: a missing server answers "connection refused" right
        // away, and the shared deadline keeps a hanging one from stalling the page.
        var checks = _candidates.Select(descriptor => ProbeAsync(descriptor, deadline.Token));

        var results = await Task.WhenAll(checks).ConfigureAwait(false);

        var found = results.Where(static suggestion => suggestion is not null)
            .Select(static suggestion => suggestion!)
            .ToArray();

        _logger?.LogDebug(
            "Local provider discovery checked {Candidates} endpoint(s) and found {Found}.",
            _candidates.Count,
            found.Length);

        return found;
    }

    private async Task<LocalProviderSuggestion?> ProbeAsync(
        ModelProviderDescriptor descriptor,
        CancellationToken cancellationToken)
    {
        // CreateFor fills in the kind's default endpoint and model placeholder, so the probe is
        // exactly the request the settings page would send after the suggestion is applied.
        var profile = ModelProviderProfile.CreateFor(descriptor.Kind);

        ModelCatalogResult result;

        try
        {
            result = await _catalog.GetModelsAsync(profile, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Either the caller cancelled or the shared deadline elapsed; both mean "no answer".
            return null;
        }
        catch (Exception ex)
        {
            // Discovery must never break the page: any surprise counts as "not reachable".
            _logger?.LogDebug(ex, "Local provider {Kind} could not be discovered.", descriptor.Kind);
            return null;
        }

        if (!result.IsSuccess)
        {
            _logger?.LogDebug(
                "Local provider {Kind} at {Endpoint} did not answer: {Failure}.",
                descriptor.Kind,
                descriptor.DefaultEndpoint,
                result.Failure);

            return null;
        }

        // A provider that answers with an empty list is still running and worth offering; only the
        // model prefill is skipped then.
        var suggestedModel = result.Models.Count > 0 ? result.Models[0].Id : null;

        return new LocalProviderSuggestion(
            descriptor.Kind,
            descriptor.DisplayNameKey,
            descriptor.DefaultEndpoint,
            result.Models.Count,
            suggestedModel);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One configured model provider. Everything the kernel service needs — endpoint, model, key and
/// headers — comes from here, so no provider-specific value has to be hardcoded anywhere else.
/// </summary>
public sealed class ModelProviderProfile
{
    /// <summary>Stable identifier; referenced by agents that pin a provider.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Name shown in the settings page; empty means the kind's default name is used.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Kind of provider, which selects endpoint defaults, headers and the key policy.</summary>
    [JsonConverter(typeof(ModelProviderKindJsonConverter))]
    public ModelProviderKind Kind { get; set; } = ModelProviderKind.LmStudio;

    /// <summary>Base address of the OpenAI-compatible API, e.g. <c>http://localhost:1234/v1</c>.</summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>Model identifier passed to the provider.</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// The key in plain text. Only exists in memory: the settings service moves it into
    /// <see cref="ApiKeyProtected"/> before the file is written and restores it on load.
    /// </summary>
    [JsonIgnore]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// The key as it is persisted. Holds the protected blob produced by the key protector, or
    /// <see langword="null"/> when no key was configured.
    /// </summary>
    public string? ApiKeyProtected { get; set; }

    /// <summary>Extra or overriding HTTP headers; the kind's defaults stay in effect.</summary>
    public Dictionary<string, string> Headers { get; set; } = [];

    /// <summary>Gets the descriptor (endpoint default, headers, key policy) of this profile's kind.</summary>
    [JsonIgnore]
    public ModelProviderDescriptor Descriptor => ModelProviderDefaults.For(Kind);

    /// <summary>Gets a value indicating whether the provider needs a real key to answer.</summary>
    [JsonIgnore]
    public bool RequiresApiKey => Descriptor.RequiresApiKey;

    /// <summary>Gets a value indicating whether a key is configured at all.</summary>
    [JsonIgnore]
    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>
    /// Gets a name for messages and logs: the configured display name, or the kind's enum name when
    /// the user left it empty.
    /// </summary>
    [JsonIgnore]
    public string DisplayNameOrKind =>
        string.IsNullOrWhiteSpace(DisplayName) ? Kind.ToString() : DisplayName.Trim();

    /// <summary>
    /// Gets the model id actually sent: the configured one, or the kind's placeholder. Semantic
    /// Kernel rejects an empty id, while LM Studio ignores the value entirely.
    /// </summary>
    [JsonIgnore]
    public string EffectiveModel =>
        string.IsNullOrWhiteSpace(Model) ? Descriptor.PlaceholderModel : Model.Trim();

    /// <summary>
    /// Gets the key actually sent with a request: the configured one, or the kind's placeholder.
    /// The OpenAI connector rejects an empty key, local providers accept any non-empty string.
    /// </summary>
    [JsonIgnore]
    public string EffectiveApiKey =>
        string.IsNullOrWhiteSpace(ApiKey) ? Descriptor.PlaceholderApiKey : ApiKey.Trim();

    /// <summary>
    /// Gets a value indicating whether the profile can be used as it is. A cloud provider without
    /// a key is not usable; a local one only needs a parseable endpoint.
    /// </summary>
    [JsonIgnore]
    public bool IsUsable =>
        TryGetEndpointUri(out _)
        && EffectiveModel.Length > 0
        && (!RequiresApiKey || HasApiKey);

    /// <summary>
    /// Gets the headers of a request: the kind's defaults overlaid by the profile's own entries.
    /// </summary>
    /// <returns>Never <see langword="null"/>; empty when neither source defines a header.</returns>
    public IReadOnlyDictionary<string, string> GetEffectiveHeaders()
    {
        if (Headers.Count == 0)
        {
            return Descriptor.DefaultHeaders;
        }

        var merged = new Dictionary<string, string>(
            Descriptor.DefaultHeaders,
            StringComparer.OrdinalIgnoreCase);

        foreach (var (name, value) in Headers)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            merged[name.Trim()] = value;
        }

        return merged;
    }

    /// <summary>
    /// Parses <see cref="Endpoint"/> into an absolute HTTP(S) address.
    /// </summary>
    /// <param name="uri">The parsed address, when the call succeeds.</param>
    /// <returns><see langword="true"/> when the endpoint is usable.</returns>
    public bool TryGetEndpointUri(out Uri uri)
    {
        uri = null!;

        if (string.IsNullOrWhiteSpace(Endpoint))
        {
            return false;
        }

        if (!Uri.TryCreate(Endpoint.Trim(), UriKind.Absolute, out var parsed))
        {
            return false;
        }

        if (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        uri = parsed;
        return true;
    }

    /// <summary>
    /// Gets a value that changes whenever anything request-relevant changes. The kernel service
    /// caches built kernels per fingerprint, so a profile switch takes effect without a restart.
    /// </summary>
    [JsonIgnore]
    public string Fingerprint
    {
        get
        {
            var headers = string.Join(
                ";",
                GetEffectiveHeaders()
                    .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(pair => $"{pair.Key}={pair.Value}"));

            return string.Join(
                "|",
                Kind.ToString("D"),
                Endpoint.Trim(),
                EffectiveModel,
                EffectiveApiKey,
                headers);
        }
    }

    /// <summary>Creates a profile pre-filled with the defaults of a kind.</summary>
    /// <param name="kind">Kind to start from.</param>
    /// <returns>A usable, unsaved profile.</returns>
    public static ModelProviderProfile CreateFor(ModelProviderKind kind)
    {
        var descriptor = ModelProviderDefaults.For(kind);

        return new ModelProviderProfile
        {
            Kind = descriptor.Kind,
            Endpoint = descriptor.DefaultEndpoint,
            Model = string.Empty,
        };
    }

    /// <summary>Creates a detached copy, so an editor can be cancelled without side effects.</summary>
    /// <returns>A copy that shares no mutable state with this instance.</returns>
    public ModelProviderProfile Clone() => new()
    {
        Id = Id,
        DisplayName = DisplayName,
        Kind = Kind,
        Endpoint = Endpoint,
        Model = Model,
        ApiKey = ApiKey,
        ApiKeyProtected = ApiKeyProtected,
        Headers = new Dictionary<string, string>(Headers, StringComparer.OrdinalIgnoreCase),
    };

    /// <summary>Copies the editable values of another profile onto this one, keeping its identity.</summary>
    /// <param name="other">Profile to take the values from.</param>
    public void CopyFrom(ModelProviderProfile other)
    {
        ArgumentNullException.ThrowIfNull(other);

        DisplayName = other.DisplayName;
        Kind = other.Kind;
        Endpoint = other.Endpoint;
        Model = other.Model;
        ApiKey = other.ApiKey;
        Headers = new Dictionary<string, string>(other.Headers, StringComparer.OrdinalIgnoreCase);
    }
}

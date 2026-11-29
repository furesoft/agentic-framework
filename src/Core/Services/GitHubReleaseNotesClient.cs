using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>Reads release descriptions from the public GitHub repository API.</summary>
public sealed class GitHubReleaseNotesClient
{
    private static readonly Uri ApiOrigin = new("https://api.github.com/");

    private readonly HttpClient _httpClient;
    private readonly string _owner;
    private readonly string _repository;

    /// <summary>Creates a client for one repository.</summary>
    /// <param name="httpClient">HTTP client used to request the release API.</param>
    /// <param name="repositoryUrl">Public GitHub repository URL, such as <c>https://github.com/owner/repo</c>.</param>
    public GitHubReleaseNotesClient(HttpClient httpClient, string repositoryUrl)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(repositoryUrl);

        if (!Uri.TryCreate(repositoryUrl, UriKind.Absolute, out var repositoryUri)
            || repositoryUri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(repositoryUri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrEmpty(repositoryUri.Query)
            || !string.IsNullOrEmpty(repositoryUri.Fragment))
        {
            throw new ArgumentException("The repository URL must be an absolute HTTPS GitHub URL.", nameof(repositoryUrl));
        }

        var segments = repositoryUri.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(Uri.UnescapeDataString)
            .ToArray();
        if (segments.Length != 2 || segments.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("The repository URL must contain an owner and repository name.", nameof(repositoryUrl));
        }

        _httpClient = httpClient;
        _owner = segments[0];
        _repository = segments[1];
    }

    /// <summary>Gets the release body for the tag corresponding to a Velopack version.</summary>
    /// <param name="version">The semantic version reported by Velopack.</param>
    /// <param name="cancellationToken">Token used to cancel the API request.</param>
    /// <returns>The release's Markdown body, or <see langword="null"/> when it has no notes.</returns>
    public async Task<string?> GetReleaseNotesAsync(
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        var tag = version.StartsWith('v') ? version : $"v{version}";
        var path = string.Join(
            '/',
            "repos",
            Uri.EscapeDataString(_owner),
            Uri.EscapeDataString(_repository),
            "releases",
            "tags",
            Uri.EscapeDataString(tag));
        var requestUri = new Uri(ApiOrigin, path);

        using var response = await _httpClient
            .GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        await using var content = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        using var document = await JsonDocument
            .ParseAsync(content, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var root = document.RootElement;
        if (!root.TryGetProperty("tag_name", out var tagElement)
            || tagElement.ValueKind != JsonValueKind.String
            || !string.Equals(tagElement.GetString(), tag, StringComparison.Ordinal))
        {
            throw new JsonException("The release API returned a different or missing tag.");
        }

        if (!root.TryGetProperty("body", out var bodyElement)
            || bodyElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var body = bodyElement.GetString();
        return string.IsNullOrWhiteSpace(body) ? null : body.Trim();
    }
}

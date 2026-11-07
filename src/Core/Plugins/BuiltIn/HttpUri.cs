using System;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>Validation helper shared by the plugins that access the web.</summary>
internal static class HttpUri
{
    /// <summary>Parses an absolute http or https URL.</summary>
    /// <param name="url">Value to parse.</param>
    /// <returns>The parsed <see cref="Uri"/>.</returns>
    /// <exception cref="ArgumentException">The value is not an absolute http or https URL.</exception>
    internal static Uri Parse(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException($"'{url}' is not an absolute URL.", nameof(url));
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException(
                $"Only http and https URLs are supported, but the scheme was '{uri.Scheme}'.",
                nameof(url));
        }

        return uri;
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Plugins.Marketplace;

/// <summary>
/// Decides whether a NuGet search hit belongs to this application's plugin ecosystem.
/// </summary>
/// <remarks>
/// The public feed holds hundreds of thousands of packages, and only a fraction of them can be
/// plugged into an agent workspace. The marketplace therefore refuses to show a hit unless it is
/// connected to the Semantic Kernel or carries the <see cref="AgenticFrameworkTag"/> tag, so a
/// search never turns into a general-purpose package browser.
/// </remarks>
public static class PluginPackageRelevance
{
    /// <summary>Tag a package uses to declare that it targets this agent framework.</summary>
    public const string AgenticFrameworkTag = "agentic-framework";

    /// <summary>Tag a package uses to declare that it is a Semantic Kernel plugin.</summary>
    public const string SemanticKernelTag = "semantickernel";

    // Comparison happens on a normalized form: lower case and letters/digits only. That way the
    // common spellings "semantic-kernel", "SemanticKernel" and "semantic_kernel" all collapse to
    // the same marker instead of needing an enumeration of every separator a maintainer picked.
    private const string SemanticKernelMarker = "semantickernel";
    private const string AgenticFrameworkMarker = "agenticframework";

    private static readonly string[] BrowsingQueryValues = [SemanticKernelTag, AgenticFrameworkTag];

    /// <summary>
    /// Gets the queries an empty search runs, which is how the marketplace offers a useful
    /// starting point without inventing a recommendation of its own.
    /// </summary>
    public static IReadOnlyList<string> BrowsingQueries => BrowsingQueryValues;

    /// <summary>
    /// Resolves the search terms for a query: the trimmed query itself, or the ecosystem markers
    /// when the query is blank.
    /// </summary>
    /// <param name="query">Raw query typed by the user; may be empty.</param>
    /// <returns>The terms to send to the feed, in the order they should be searched.</returns>
    public static IReadOnlyList<string> ResolveSearchTerms(string? query)
    {
        var trimmed = query?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? BrowsingQueryValues : [trimmed];
    }

    /// <summary>
    /// Returns whether the package belongs to the ecosystem, either because one of its tags
    /// matches or because its id or description points at the Semantic Kernel.
    /// </summary>
    /// <param name="package">Package returned by the feed.</param>
    /// <returns><see langword="true"/> when the marketplace may show the package.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="package"/> is <c>null</c>.</exception>
    public static bool IsRelevant(NuGetPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(package);

        foreach (var tag in package.Tags)
        {
            var marker = Normalize(tag);

            if (marker.Contains(SemanticKernelMarker, StringComparison.Ordinal) ||
                marker.Contains(AgenticFrameworkMarker, StringComparison.Ordinal))
            {
                return true;
            }
        }

        var packageId = Normalize(package.PackageId);

        if (packageId.Contains(SemanticKernelMarker, StringComparison.Ordinal) ||
            packageId.Contains(AgenticFrameworkMarker, StringComparison.Ordinal))
        {
            return true;
        }

        return Normalize(package.Description).Contains(SemanticKernelMarker, StringComparison.Ordinal);
    }

    /// <summary>
    /// Keeps the relevant packages of a feed answer, preserving the feed's relevance ranking.
    /// </summary>
    /// <param name="packages">Packages returned by the feed.</param>
    /// <returns>The subset the marketplace may show.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="packages"/> is <c>null</c>.</exception>
    public static IReadOnlyList<NuGetPluginPackage> Filter(IEnumerable<NuGetPluginPackage> packages)
    {
        ArgumentNullException.ThrowIfNull(packages);

        var relevant = new List<NuGetPluginPackage>();

        foreach (var package in packages)
        {
            if (IsRelevant(package))
            {
                relevant.Add(package);
            }
        }

        return relevant;
    }

    private static string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }
}

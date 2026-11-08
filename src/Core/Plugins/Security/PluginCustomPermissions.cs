using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Security;

/// <summary>
/// Helpers around custom capabilities: validating the namespace of a declaration, normalising the
/// persisted ids and testing coverage.
/// </summary>
/// <remarks>
/// Custom ids are persisted in lower case, so comparisons are ordinal and case-insensitive. The
/// original spelling is kept only for display purposes.
/// </remarks>
public static class PluginCustomPermissions
{
    /// <summary>Separator between the declaring plugin id and the capability name.</summary>
    public const char NamespaceSeparator = '/';

    /// <summary>
    /// Determines whether an id belongs to a plugin id, which means it starts with
    /// <c>{pluginId}/</c> and carries a non-empty name behind the separator.
    /// </summary>
    /// <param name="pluginId">Id of the declaring plugin.</param>
    /// <param name="customId">Custom id to test.</param>
    /// <returns><see langword="true"/> when the id is namespaced with <paramref name="pluginId"/>.</returns>
    public static bool BelongsTo(string pluginId, string? customId)
    {
        if (string.IsNullOrWhiteSpace(pluginId) || string.IsNullOrWhiteSpace(customId))
        {
            return false;
        }

        var prefix = Normalize(pluginId) + NamespaceSeparator;
        var normalized = Normalize(customId);

        return normalized.Length > prefix.Length &&
               normalized.StartsWith(prefix, StringComparison.Ordinal);
    }

    /// <summary>
    /// Validates and de-duplicates a package's declarations: ids that are not namespaced with
    /// <paramref name="pluginId"/>, are empty or repeat an earlier declaration are dropped and
    /// reported in <paramref name="invalidIds"/>.
    /// </summary>
    /// <param name="pluginId">Id of the declaring package.</param>
    /// <param name="declarations">Declarations of every contributor, in load order.</param>
    /// <param name="invalidIds">Rejected ids, in declaration order.</param>
    /// <returns>The valid, distinct declarations in declaration order.</returns>
    public static IReadOnlyList<PluginCustomPermission> Validate(
        string pluginId,
        IEnumerable<PluginCustomPermission>? declarations,
        out IReadOnlyList<string> invalidIds)
    {
        var valid = new List<PluginCustomPermission>();
        var invalid = new List<string>();

        if (declarations is null)
        {
            invalidIds = invalid;
            return valid;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var declaration in declarations)
        {
            if (!BelongsTo(pluginId, declaration.Id))
            {
                invalid.Add(string.IsNullOrWhiteSpace(declaration.Id)
                    ? string.Empty
                    : declaration.Id.Trim());
                continue;
            }

            if (!seen.Add(Normalize(declaration.Id)))
            {
                // A duplicate is not an error the user has to act on: the first declaration wins.
                continue;
            }

            valid.Add(declaration with
            {
                Id = Normalize(declaration.Id),
                DisplayName = string.IsNullOrWhiteSpace(declaration.DisplayName)
                    ? NameOf(declaration.Id)
                    : declaration.DisplayName.Trim(),
                Description = string.IsNullOrWhiteSpace(declaration.Description)
                    ? null
                    : declaration.Description.Trim(),
            });
        }

        invalidIds = invalid;

        return valid;
    }

    /// <summary>
    /// Normalises a set of ids for persistence: trimmed, lower case, empty values removed,
    /// duplicates collapsed, order preserved.
    /// </summary>
    /// <param name="ids">Ids to normalise.</param>
    /// <returns>The normalised ids, or an empty list when nothing remains.</returns>
    public static IReadOnlyList<string> NormalizeSet(IEnumerable<string>? ids)
    {
        var result = new List<string>();

        if (ids is null)
        {
            return result;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var id in ids)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var normalized = Normalize(id);

            if (seen.Add(normalized))
            {
                result.Add(normalized);
            }
        }

        return result;
    }

    /// <summary>
    /// Determines whether an approved set covers every required custom id.
    /// </summary>
    /// <param name="granted">Approved ids.</param>
    /// <param name="required">Required ids; an empty sequence is always covered.</param>
    /// <returns><see langword="true"/> when no required id is missing.</returns>
    public static bool Covers(IEnumerable<string>? granted, IEnumerable<string>? required) =>
        Missing(granted, required).Count == 0;

    /// <summary>
    /// Lists the required ids the user has not approved, in requirement order.
    /// </summary>
    /// <param name="granted">Approved ids.</param>
    /// <param name="required">Required ids.</param>
    /// <returns>The missing ids, or an empty list when everything is approved.</returns>
    public static IReadOnlyList<string> Missing(
        IEnumerable<string>? granted,
        IEnumerable<string>? required)
    {
        var approved = new HashSet<string>(NormalizeSet(granted), StringComparer.Ordinal);
        var missing = new List<string>();

        foreach (var id in NormalizeSet(required))
        {
            if (!approved.Contains(id))
            {
                missing.Add(id);
            }
        }

        return missing;
    }

    /// <summary>Gets the short name behind the namespace separator, or the whole id when there is none.</summary>
    /// <param name="customId">Custom id, for example <c>com.example.weather/alerts</c>.</param>
    /// <returns>The name behind the last separator, or the trimmed id.</returns>
    public static string NameOf(string? customId)
    {
        if (string.IsNullOrWhiteSpace(customId))
        {
            return string.Empty;
        }

        var trimmed = customId.Trim();
        var index = trimmed.LastIndexOf(NamespaceSeparator);

        return index >= 0 && index < trimmed.Length - 1
            ? trimmed[(index + 1)..]
            : trimmed;
    }

    /// <summary>Normalises a single id: trimmed and lower cased.</summary>
    /// <param name="id">Id to normalise.</param>
    /// <returns>The normalised id, or an empty string.</returns>
    public static string Normalize(string? id) =>
        string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim().ToLowerInvariant();
}

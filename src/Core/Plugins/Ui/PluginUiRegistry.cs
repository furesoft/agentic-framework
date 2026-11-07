using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Ui;

/// <summary>
/// Default registry: keeps the contributed pages in memory and raises
/// <see cref="PagesChanged"/> after every modification.
/// </summary>
/// <remarks>
/// Registration replaces the pages of the same plugin and ignores a navigation key that another
/// plugin already uses; the first registration of a key wins so two plugins cannot fight over one
/// navigation entry.
/// </remarks>
public sealed class PluginUiRegistry : IPluginUiRegistry
{
    private readonly Lock _sync = new();
    private readonly List<PluginPage> _pages = [];

    /// <inheritdoc />
    public IReadOnlyList<PluginPage> Pages
    {
        get
        {
            lock (_sync)
            {
                return [.. _pages];
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? PagesChanged;

    /// <inheritdoc />
    public IReadOnlyList<PluginPage> Register(IUiPlugin plugin)
    {
        ArgumentNullException.ThrowIfNull(plugin);

        List<PluginPage> added;

        lock (_sync)
        {
            // A reload of the same plugin must not duplicate its entries.
            _pages.RemoveAll(page => string.Equals(page.PluginId, plugin.Id, StringComparison.OrdinalIgnoreCase));

            added = [];

            foreach (var contribution in plugin.Views)
            {
                if (contribution is null)
                {
                    continue;
                }

                var taken = _pages.Any(page =>
                    string.Equals(page.NavigationKey, contribution.NavigationKey, StringComparison.OrdinalIgnoreCase));

                if (taken)
                {
                    continue;
                }

                var page = new PluginPage(plugin.Id, contribution);
                _pages.Add(page);
                added.Add(page);
            }

            Sort(_pages);
        }

        if (added.Count > 0)
        {
            PagesChanged?.Invoke(this, EventArgs.Empty);
        }

        return added;
    }

    /// <inheritdoc />
    public IReadOnlyList<PluginPage> Unregister(string pluginId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginId);

        List<PluginPage> removed;

        lock (_sync)
        {
            removed = [.. _pages.Where(page =>
                string.Equals(page.PluginId, pluginId, StringComparison.OrdinalIgnoreCase))];

            foreach (var page in removed)
            {
                _pages.Remove(page);
            }
        }

        if (removed.Count > 0)
        {
            PagesChanged?.Invoke(this, EventArgs.Empty);
        }

        return removed;
    }

    /// <inheritdoc />
    public void Clear()
    {
        bool hadPages;

        lock (_sync)
        {
            hadPages = _pages.Count > 0;
            _pages.Clear();
        }

        if (hadPages)
        {
            PagesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static void Sort(List<PluginPage> pages)
    {
        // Stable order: sort order first, then the title so equal orders still render predictably.
        pages.Sort((left, right) =>
        {
            var byOrder = left.SortOrder.CompareTo(right.SortOrder);

            return byOrder != 0
                ? byOrder
                : string.Compare(left.Title, right.Title, StringComparison.CurrentCultureIgnoreCase);
        });
    }
}

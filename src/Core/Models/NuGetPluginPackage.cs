using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A single hit of a NuGet package search that may contain one or more plugins.
/// Only the fields needed to render a marketplace entry are carried, so the result stays
/// independent of the NuGet client types.
/// </summary>
public sealed class NuGetPluginPackage
{
    /// <summary>Package id, for example <c>SemanticKernel.Plugins.MsGraph</c>.</summary>
    public string PackageId { get; set; } = string.Empty;

    /// <summary>Version the search resolved to (the highest match, honouring the prerelease flag).</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>Optional display title of the package.</summary>
    public string? Title { get; set; }

    /// <summary>Optional package description shown below the title.</summary>
    public string? Description { get; set; }

    /// <summary>Optional list of package authors as published on nuget.org.</summary>
    public string? Authors { get; set; }

    /// <summary>
    /// Tags the feed reports for the package, split on the separators the feed uses. Empty when the
    /// feed reports none; used to decide whether the package belongs to the plugin ecosystem.
    /// </summary>
    public IReadOnlyList<string> Tags { get; set; } = [];

    /// <summary>Total download count reported by the feed, when available.</summary>
    public long? DownloadCount { get; set; }

    /// <summary>Absolute URL of the package icon, when available.</summary>
    public string? IconUrl { get; set; }

    /// <summary>Absolute URL of the package project page, when available.</summary>
    public string? ProjectUrl { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="Version"/> is a prerelease version.</summary>
    public bool IsPrerelease { get; set; }

    /// <summary>Publication timestamp of <see cref="Version"/>, when available.</summary>
    public DateTimeOffset? Published { get; set; }
}

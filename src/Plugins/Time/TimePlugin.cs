using System;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace Example.Time;

/// <summary>
/// Example plugin that contributes clock functions to the agent and nothing else.
/// </summary>
/// <remarks>
/// A plugin class only has to be exported: the host discovers the MEF exports of
/// <see cref="IAgentWorkspacePlugin"/>, <see cref="IAgentPlugin"/> and <see cref="IUiPlugin"/>
/// and wires the matching capabilities. This one exposes no UI page and needs no permissions.
/// </remarks>
[Export(typeof(IAgentWorkspacePlugin))]
[Export(typeof(IAgentPlugin))]
public sealed class TimePlugin : IAgentPlugin
{
    /// <inheritdoc />
    public string Id => "example.time";

    /// <inheritdoc />
    public string Name => Localize("Plugins.Example.Time.Name", "Clock functions");

    /// <inheritdoc />
    public string? Version => typeof(TimePlugin).Assembly.GetName().Version?.ToString(3);

    /// <inheritdoc />
    public string? Author => "Avalonia Agent Workspace";

    /// <inheritdoc />
    public string? Description => Localize(
        "Plugins.Example.Time.Description",
        "Tells the agent the current time, date and weekday.");

    /// <inheritdoc />
    public object AgentFunctions => this;

    /// <summary>Current time as an ISO-8601 string including the UTC offset.</summary>
    [KernelFunction("get_current_time")]
    [Description("Returns the current time as an ISO-8601 string including the UTC offset.")]
    public string GetCurrentTime()
        => DateTimeOffset.Now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    /// <summary>Current date in ISO format.</summary>
    [KernelFunction("get_current_date")]
    [Description("Returns the current date as an ISO-8601 date string (yyyy-MM-dd).")]
    public string GetCurrentDate()
        => DateTimeOffset.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Current weekday name in the current UI language.</summary>
    [KernelFunction("get_current_weekday")]
    [Description("Returns the current weekday name, for example 'Monday'.")]
    public string GetCurrentWeekday()
    {
        var culture = LocalizationLocator.Current?.CurrentCulture ?? CultureInfo.CurrentCulture;
        return DateTimeOffset.Now.ToString("dddd", culture);
    }

    private static string Localize(string key, string fallback)
    {
        var localization = LocalizationLocator.Current;
        if (localization is null)
        {
            return fallback;
        }

        // The service returns the key itself when the resource is missing.
        var value = localization.Get(key);
        return string.IsNullOrWhiteSpace(value) || value == key ? fallback : value;
    }
}

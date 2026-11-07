using System;
using System.Collections.Generic;
using System.Net.Http;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Creates the bundled Semantic Kernel plugins and returns them together with their registration names.
/// </summary>
public static class BuiltInPlugins
{
    public const string TimePluginName = "Time";
    public const string FilePluginName = "FileIO";
    public const string HttpPluginName = "Http";
    public const string SystemInfoPluginName = "SystemInfo";
    public const string WebScraperPluginName = "WebScraper";
    public const string UtcpBridgePluginName = UtcpBridgePlugin.PluginName;

    /// <summary>
    /// Gets the names of all bundled plugins. Used to tell built-in references in an agent card
    /// apart from plugins the importing machine has to provide itself.
    /// </summary>
    public static IReadOnlyList<string> KnownNames { get; } =
    [
        TimePluginName,
        FilePluginName,
        HttpPluginName,
        SystemInfoPluginName,
        WebScraperPluginName,
        UtcpBridgePluginName,
    ];

    /// <summary>
    /// Builds all default plugins. The file plugin operates exclusively inside
    /// <c>{data directory}/workspace</c>. The UTCP bridge is appended last because it
    /// exposes every plugin created above over JSON-RPC.
    /// </summary>
    public static IReadOnlyList<(string Name, object Plugin)> Create(
        IAppSettingsService settings,
        HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var plugins = new List<(string Name, object Plugin)>
        {
            (TimePluginName, new TimePlugin()),
            (FilePluginName, new FileIOPlugin(ResolveWorkspaceDirectory(settings))),
            (HttpPluginName, new HttpPlugin(httpClient)),
            (SystemInfoPluginName, new SystemInfoPlugin()),
            (WebScraperPluginName, new WebScraperPlugin(httpClient)),
        };

        plugins.Add((UtcpBridgePluginName, UtcpBridgePlugin.FromPlugins(plugins)));

        return plugins;
    }

    /// <summary>Working directory of the file plugin (<c>{data directory}/workspace</c>).</summary>
    public static string ResolveWorkspaceDirectory(IAppSettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var dataDirectory = settings.Current.DataDirectory;

        if (string.IsNullOrWhiteSpace(dataDirectory))
        {
            dataDirectory = AppSettingsService.DefaultDataDirectory;
        }

        return System.IO.Path.Combine(dataDirectory!, "workspace");
    }
}

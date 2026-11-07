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

    /// <summary>
    /// Builds all default plugins. The file plugin operates exclusively inside
    /// <c>{data directory}/workspace</c>.
    /// </summary>
    public static IReadOnlyList<(string Name, object Plugin)> Create(
        IAppSettingsService settings,
        HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return
        [
            (TimePluginName, new TimePlugin()),
            (FilePluginName, new FileIOPlugin(ResolveWorkspaceDirectory(settings))),
            (HttpPluginName, new HttpPlugin(httpClient)),
            (SystemInfoPluginName, new SystemInfoPlugin()),
        ];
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

using System;
using System.Collections.Generic;
using System.Net.Http;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Erzeugt die mitgelieferten Semantic-Kernel-Plugins und liefert sie mit ihren Registrierungsnamen.
/// </summary>
public static class BuiltInPlugins
{
    public const string TimePluginName = "Time";
    public const string FilePluginName = "FileIO";
    public const string HttpPluginName = "Http";
    public const string SystemInfoPluginName = "SystemInfo";

    /// <summary>
    /// Baut alle Standard-Plugins. Das Datei-Plugin arbeitet ausschließlich innerhalb von
    /// <c>{Datenverzeichnis}/workspace</c>.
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

    /// <summary>Arbeitsverzeichnis des Datei-Plugins (<c>{Datenverzeichnis}/workspace</c>).</summary>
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

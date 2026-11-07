using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.DependencyInjection;

/// <summary>
/// Registriert alle Core-Dienste (Einstellungen, Lokalisierung, Semantic Kernel).
/// </summary>
public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddCoreServices(
        this IServiceCollection services,
        Action<LocalizationOptions>? configureLocalization = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var localizationOptions = new LocalizationOptions();
        configureLocalization?.Invoke(localizationOptions);
        services.AddSingleton(localizationOptions);

        services.AddSingleton<IAppSettingsService>(_ =>
        {
            var service = new AppSettingsService();
            service.Load();
            return service;
        });

        services.AddSingleton<ILocalizationService>(sp =>
        {
            var settings = sp.GetRequiredService<IAppSettingsService>().Current;
            var service = new LocalizationService(localizationOptions);
            var startupCulture = LocalizationService.ResolveStartupCulture(
                settings.Language,
                service.AvailableCultures);

            service.SetCulture(startupCulture);
            return service;
        });

        services.AddSingleton<ISemanticKernelService>(sp =>
        {
            var settingsService = sp.GetRequiredService<IAppSettingsService>();
            var kernelService = new SemanticKernelService(
                settingsService,
                sp.GetService<ILogger<SemanticKernelService>>());

            foreach (var (name, plugin) in BuiltInPlugins.Create(settingsService))
            {
                kernelService.RegisterPlugin(plugin, name);
            }

            return kernelService;
        });

        services.AddTransient<IMCPServerAdapter>(sp =>
            new LocalMcpAdapter(sp.GetService<ILoggerFactory>()));

        return services;
    }
}

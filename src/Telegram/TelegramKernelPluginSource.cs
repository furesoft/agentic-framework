using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Contributes the <c>send_telegram_message</c> kernel function to the kernel.
/// </summary>
/// <remarks>
/// The module cannot be referenced by the kernel factory (the core must stay free of the channel),
/// so it plugs itself in through <see cref="IKernelPluginSource"/>. The plugin is built lazily, on
/// first use: the kernel service is a singleton that is created early, and resolving the plugin
/// eagerly would create the bridge before the settings are loaded.
/// </remarks>
internal sealed class TelegramKernelPluginSource(IServiceProvider services) : IKernelPluginSource
{
    /// <inheritdoc />
    public string Name => TelegramPlugin.PluginName;

    /// <inheritdoc />
    public object CreatePlugin() => new TelegramPlugin(
        services.GetRequiredService<IAppSettingsService>(),
        services.GetRequiredService<ITelegramBotApiFactory>(),
        services.GetRequiredService<ISecretProtector>(),
        services.GetRequiredService<ILocalizationService>(),
        services.GetService<ILogger<TelegramPlugin>>());
}

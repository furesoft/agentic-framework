using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Telegram;

/// <summary>
/// Registers the Telegram channel as one self-contained module.
/// </summary>
/// <remarks>
/// Everything the module needs lives in <c>src/Core/Telegram</c>: the models, the contracts, the Bot
/// API client, the bridge and the kernel plugin. The rest of the core only knows the entry points it
/// has to call - <see cref="ITelegramBridge"/> for the settings page and <see cref="TelegramPlugin"/>
/// for the kernel - so the channel can be changed or removed without touching the other services.
/// </remarks>
public static class TelegramModule
{
    /// <summary>Adds every Telegram service to the container.</summary>
    /// <param name="services">The container.</param>
    /// <returns>The container, so calls can be chained.</returns>
    public static IServiceCollection AddTelegramModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ITelegramBotApiFactory>(_ => new TelegramBotApiFactory());

        services.TryAddSingleton<ITelegramOffsetStore>(sp =>
        {
            var settings = sp.GetRequiredService<IAppSettingsService>();

            return new TelegramOffsetStore(
                Path.Combine(AppSettingsPaths.ResolveDataDirectory(settings.Current), "telegram-offset.json"));
        });

        // The same split as for the modal tool approval: the core asks, the host shows a dialog.
        // Without a host implementation the chat is told its own identifier instead.
        services.TryAddSingleton<ITelegramChatApprovalPrompt, NullTelegramChatApprovalPrompt>();

        // The channel that polls Telegram. Registered as a singleton because its state, its offset
        // and its per-chat queues have to survive a page switch.
        services.AddSingleton<ITelegramBridge>(sp =>
            new TelegramBridge(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<ITelegramBotApiFactory>(),
                sp.GetRequiredService<ITelegramOffsetStore>(),
                sp.GetRequiredService<ISecretProtector>(),
                sp.GetRequiredService<ISemanticKernelService>(),
                sp.GetRequiredService<IChatSessionStore>(),
                sp.GetRequiredService<IAgentConfigStore>(),
                sp.GetRequiredService<IChatAttachmentStore>(),
                sp.GetRequiredService<ISpeechRecognitionService>(),
                sp.GetRequiredService<ISpeechAudioFileService>(),
                sp.GetRequiredService<ILocalizationService>(),
                sp.GetRequiredService<ILogger<TelegramBridge>>(),
                sp.GetRequiredService<ITelegramChatApprovalPrompt>()));

        // Builds the kernel plugin on demand: the kernel service is a singleton that is created
        // lazily, so resolving the plugin eagerly would create the bridge before its settings are
        // loaded.
        services.AddSingleton<Func<TelegramPlugin>>(sp => () =>
            new TelegramPlugin(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<ITelegramBotApiFactory>(),
                sp.GetRequiredService<ISecretProtector>(),
                sp.GetRequiredService<ILocalizationService>(),
                sp.GetService<ILogger<TelegramPlugin>>()));

        return services;
    }
}

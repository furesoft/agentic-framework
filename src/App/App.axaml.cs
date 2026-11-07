using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaAgentWorkspace.App.Services;
using AvaloniaAgentWorkspace.App.Theming;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.App.Views;
using AvaloniaAgentWorkspace.Core.DependencyInjection;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _services = ConfigureServices();

        var localization = _services.GetRequiredService<ILocalizationService>();
        LocalizationLocator.Current = localization;

        ApplyAppearance(_services.GetRequiredService<IAppSettingsService>());

        // Start the reachability check immediately so the chat page already knows whether the
        // configured service answers. The result is published through the service, so the window
        // does not have to wait for it.
        _ = _services.GetRequiredService<ILlmAvailabilityService>().RefreshAsync();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = _services.GetRequiredService<MainWindow>();
            desktop.ShutdownRequested += (_, _) => _services?.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddLogging(builder => builder.AddDebug().SetMinimumLevel(LogLevel.Information));
        services.AddCoreServices();

        // The clipboard only exists in the running desktop application.
        services.AddSingleton<IClipboardReader, AvaloniaClipboardReader>();

        // File dialogs need the main window, so the core no-op picker is replaced here.
        services.AddSingleton<IFilePickerService, AvaloniaFilePickerService>();

        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<AgentEditorViewModel>();
        services.AddSingleton<PromptBuilderViewModel>();
        services.AddSingleton<PluginMarketplaceViewModel>();
        services.AddSingleton<PluginManagerViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider();
    }

    private static void ApplyAppearance(IAppSettingsService settings)
    {
        ThemeApplier.Apply(settings.Current.Theme, settings.Current.AccentColor);
    }
}
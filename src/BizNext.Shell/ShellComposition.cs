using System;
using System.IO;
using BizNext.Contracts;
using BizNext.Contracts.Settings;
using BizNext.Contracts.Theming;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Settings;
using BizNext.Infrastructure.Storage;
using BizNext.Infrastructure.Widgets;
using BizNext.Modules.Notes;
using BizNext.Modules.QuickScan;
using BizNext.Modules.QuickScan.Models;
using BizNext.Modules.QuickScan.Services;
using BizNext.Modules.WeatherCalendar;
using BizNext.Shell.Theming;
using BizNext.Shell.Widgets;
using Microsoft.Extensions.DependencyInjection;
using ScanDevice.Services;

namespace BizNext.Shell;

internal static class ShellComposition
{
    internal static ServiceProvider Create(
        ApplicationSettings quickScanSettings,
        string? quickScanSettingsLoadError,
        ShellSettingsStore shellSettingsStore,
        ShellSettings shellSettings,
        string? shellSettingsLoadError,
        string? dashboardLayoutPath = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(shellSettingsStore);
        services.AddSingleton(shellSettings);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(_ => new WidgetRegistry(BuiltInWidgets.Descriptors));
        services.AddSingleton<IWidgetProvider>(provider =>
            new ClockWidgetProvider(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IWidgetProvider>(provider =>
            new GreetingWidgetProvider(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IWidgetProvider>(provider => new ModuleShortcutsWidgetProvider(
            provider.GetRequiredService<ModuleCatalog>(),
            provider.GetRequiredService<ModuleNavigationService>()));
        services.AddSingleton<WidgetProviderRegistry>();
        services.AddSingleton<DashboardLayoutService>();
        services.AddSingleton<WidgetHost>();
        services.AddSingleton<DashboardView>();
        services.AddSingleton(provider => new DashboardLayoutStore(
            provider.GetRequiredService<JsonFileStorage>(),
            dashboardLayoutPath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BizNext-Manager",
                "dashboard-layout.json")));
        services.AddSingleton<JsonFileStorage>();
        var useFakeScanner = string.Equals(
            Environment.GetEnvironmentVariable("QUICKSCAN_USE_FAKE_SCANNER"),
            "1",
            StringComparison.Ordinal);
        var quickScanSettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuickScanManager",
            useFakeScanner ? "app-settings.fake.json" : "app-settings.json");
        services.AddSingleton(new JsonApplicationSettingsStore(quickScanSettingsPath));
        services.AddSingleton(new JsonScannerConfigStore(
            useFakeScanner
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "QuickScanManager",
                    "scanner-config.fake.json")
                : null));
        services.AddSingleton<IModuleSettingsProvider>(provider => new QuickScanSettingsProvider(
            quickScanSettings,
            provider.GetRequiredService<JsonApplicationSettingsStore>(),
            provider.GetRequiredService<JsonScannerConfigStore>()));
        services.AddSingleton<ModuleSettingsRegistry>();
        services.AddSingleton<IBizNextModule>(
            _ => new QuickScanModule(quickScanSettings, quickScanSettingsLoadError));
        services.AddSingleton<IBizNextModule, NotesModule>();
        services.AddSingleton<IBizNextModule, WeatherCalendarModule>();
        services.AddSingleton<ModuleCatalog>();
        services.AddSingleton<ModuleNavigationService>();
        services.AddSingleton<ModuleViewHost>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton(provider => new MainWindow(
            provider.GetRequiredService<ModuleCatalog>(),
            provider.GetRequiredService<ModuleNavigationService>(),
            provider.GetRequiredService<ModuleViewHost>(),
            provider.GetRequiredService<DashboardView>(),
            provider.GetRequiredService<ModuleSettingsRegistry>(),
            provider.GetRequiredService<IThemeService>(),
            provider.GetRequiredService<ShellSettingsStore>(),
            provider.GetRequiredService<ShellSettings>(),
            shellSettingsLoadError));

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }
}

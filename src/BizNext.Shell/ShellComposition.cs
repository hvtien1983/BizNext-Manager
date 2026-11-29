using System;
using System.IO;
using BizNext.Contracts;
using BizNext.Contracts.Settings;
using BizNext.Contracts.Theming;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Settings;
using BizNext.Infrastructure.Storage;
using BizNext.Widgets;
using BizNext.Modules.Notes;
using BizNext.Modules.QuickScan;
using BizNext.Modules.QuickScan.Models;
using BizNext.Modules.QuickScan.Services;
using BizNext.Modules.WeatherCalendar;
using BizNext.Shell.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ScanDevice.Services;

namespace BizNext.Shell;

internal static class ShellComposition
{
    internal static IHost Create(
        ApplicationSettings quickScanSettings,
        string? quickScanSettingsLoadError,
        ShellSettingsStore shellSettingsStore,
        ShellSettings shellSettings,
        string? shellSettingsLoadError,
        string? dashboardLayoutPath = null,
        string[]? args = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args });
        var services = builder.Services;
        services.AddSingleton(shellSettingsStore);
        services.AddSingleton(shellSettings);
        services.AddSingleton(TimeProvider.System);
        var appPaths = new AppPaths();
        services.AddSingleton<IAppPaths>(appPaths);
        var modules = new List<IBizNextModule>
        {
            new QuickScanModule(quickScanSettings, quickScanSettingsLoadError, appPaths),
            new NotesModule(appPaths),
            new WeatherCalendarModule(TimeProvider.System)
        };
        modules.AddRange(PluginModuleLoader
            .Load(Path.Combine(AppContext.BaseDirectory, "Plugins"))
            .Modules);
        var widgetDescriptors = BuiltInWidgets.Descriptors
            .Concat(modules.SelectMany(module => module.WidgetDescriptors))
            .Concat(WidgetManifestCatalog.LoadFromDirectory(
                Path.Combine(AppContext.BaseDirectory, "Widgets")))
            .ToList();
        services.AddSingleton(new WidgetRegistry(widgetDescriptors));
        services.AddSingleton<IWidgetProvider>(provider =>
            new ClockWidgetProvider(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IWidgetProvider>(provider =>
            new GreetingWidgetProvider(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IWidgetProvider>(provider => new ModuleShortcutsWidgetProvider(
            provider.GetRequiredService<ModuleCatalog>(),
            provider.GetRequiredService<ModuleNavigationService>()));
        foreach (var module in modules)
        {
            foreach (var descriptor in module.WidgetDescriptors)
            {
                var provider = module.CreateWidgetProvider(descriptor.Id);
                if (provider is not null)
                {
                    services.AddSingleton(provider);
                }
            }
        }

        services.AddSingleton<WidgetProviderRegistry>();
        services.AddSingleton<DashboardLayoutService>();
        services.AddSingleton(provider => new WidgetHost(
            provider.GetRequiredService<WidgetProviderRegistry>(),
            provider.GetRequiredService<WidgetRegistry>(),
            moduleId => modules.Any(module =>
                string.Equals(module.Metadata.Id, moduleId, StringComparison.OrdinalIgnoreCase))));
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
        foreach (var module in modules)
        {
            services.AddSingleton(module);
        }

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

        return builder.Build();
    }
}

using System;
using System.IO;
using BizNext.Contracts;
using BizNext.Contracts.Settings;
using BizNext.Contracts.Storage;
using BizNext.Contracts.Theming;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure;
using BizNext.Infrastructure.Local;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Settings;
using BizNext.Infrastructure.Storage;
using BizNext.Widgets;
using BizNext.Modules.Notes;
using BizNext.Modules.Notes.Core;
using BizNext.Modules.QuickScan;
using BizNext.Modules.QuickScan.Models;
using BizNext.Modules.QuickScan.Services;
using BizNext.Modules.WeatherCalendar;
using BizNext.Shell.Theming;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ScanDevice.Services;

namespace BizNext.Shell;

internal static class ShellComposition
{
    internal static IHost Create(
        ApplicationSettings quickScanSettings,
        string? quickScanSettingsLoadError,
        ShellSettings shellSettings,
        string? shellSettingsLoadError,
        string? dashboardLayoutPath = null,
        string[]? args = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args });
        var services = builder.Services;
        services.AddSingleton(shellSettings);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IAppPaths, AppPaths>();
        services.AddSingleton<LocalDatabase>(sp =>
        {
            var paths = sp.GetRequiredService<IAppPaths>();
            var dir = paths.GetUserDirectory("local");
            Directory.CreateDirectory(dir);
            return new LocalDatabase(Path.Combine(dir, "data.db"));
        });
        var notesAppPaths = new AppPaths();
        var notesDir = notesAppPaths.GetUserDirectory("local");
        Directory.CreateDirectory(notesDir);
        var notesStorage = new ModuleStorage(new LocalDatabase(Path.Combine(notesDir, "data.db")));
        var notesService = new NotesService(notesStorage);
        services.AddSingleton<IModuleStorage>(notesStorage);
        services.AddSingleton(notesService);
        IBizNextModule notesModule = new NotesModule(notesService);
        services.AddSingleton<ShellSettingsStore>();
        services.AddSingleton<JsonFileStorage>();
        services.AddSingleton<DashboardLayoutService>();

        var appPaths = new AppPaths();
        var useFakeScanner = string.Equals(
            Environment.GetEnvironmentVariable("QUICKSCAN_USE_FAKE_SCANNER"),
            "1",
            StringComparison.Ordinal);
        var quickScanPaths = new QuickScanPaths(appPaths, useFakeScanner);
        var quickScanSettingsStore = new JsonApplicationSettingsStore(quickScanPaths.AppSettingsPath);
        var quickScanConfigStore = new JsonScannerConfigStore(quickScanPaths.ScannerConfigPath);
        var quickScanSettingsProvider = new QuickScanSettingsProvider(
            quickScanSettings,
            quickScanSettingsStore,
            quickScanConfigStore);
        services.AddSingleton(quickScanSettingsStore);
        services.AddSingleton(quickScanConfigStore);
        services.AddSingleton<IModuleSettingsProvider>(quickScanSettingsProvider);

        var modules = new List<IBizNextModule>
        {
            new QuickScanModule(
                quickScanSettings,
                quickScanSettingsLoadError,
                appPaths,
                quickScanSettingsProvider),
            new NotesModule(notesService),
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
        services.AddSingleton(provider => new WidgetHost(
            provider.GetRequiredService<WidgetProviderRegistry>(),
            provider.GetRequiredService<WidgetRegistry>(),
            moduleId => modules.Any(module =>
                string.Equals(module.Metadata.Id, moduleId, StringComparison.OrdinalIgnoreCase))));
        services.AddSingleton<DashboardView>();
        services.AddSingleton(provider => new DashboardLayoutStore(
            provider.GetRequiredService<JsonFileStorage>(),
            dashboardLayoutPath ?? Path.Combine(
                provider.GetRequiredService<IAppPaths>().Root,
                "dashboard-layout.json")));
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

        var appPathsForLogging = new AppPaths();
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(new BizNext.Infrastructure.Logging.FileLoggerProvider(appPathsForLogging.LogsDirectory));
#if DEBUG
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
#else
        builder.Logging.SetMinimumLevel(LogLevel.Information);
#endif

        return builder.Build();
    }
}
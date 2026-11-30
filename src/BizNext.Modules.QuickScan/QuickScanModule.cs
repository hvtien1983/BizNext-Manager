using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;
using BizNext.Modules.QuickScan.Models;

namespace BizNext.Modules.QuickScan;

public sealed class QuickScanModule : IBizNextModule
{
    private readonly ApplicationSettings _applicationSettings;
    private readonly string? _settingsLoadError;
    private readonly IAppPaths _appPaths;
    private readonly QuickScanSettingsProvider? _settingsProvider;
    private QuickScanView? _view;

    public QuickScanModule(
        ApplicationSettings applicationSettings,
        string? settingsLoadError,
        IAppPaths appPaths,
        QuickScanSettingsProvider? settingsProvider = null)
    {
        _applicationSettings = applicationSettings;
        _settingsLoadError = settingsLoadError;
        _appPaths = appPaths;
        _settingsProvider = settingsProvider;
        if (_settingsProvider is not null)
        {
            _settingsProvider.SettingsChanged += ApplySettings;
        }
    }

    public BizNextModuleMetadata Metadata { get; } = new(
        "biznext.module.quickscan",
        "QuickScan",
        "Quét tài liệu, ghép trang và quản lý PDF.",
        "Tài liệu")
    {
        Icon = "Printer",
        Order = 1
    };

    public object CreateView()
    {
        _view = new QuickScanView(_applicationSettings, _settingsLoadError, _appPaths);
        return _view;
    }

    public IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; } = [];

    public IWidgetProvider? CreateWidgetProvider(string widgetId) => null;

    private void ApplySettings(ApplicationSettings settings) =>
        _view?.ApplyApplicationSettings(settings);
}
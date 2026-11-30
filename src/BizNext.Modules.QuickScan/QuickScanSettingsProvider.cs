using System.IO;
using BizNext.Contracts.Settings;
using BizNext.Modules.QuickScan.Models;
using BizNext.Modules.QuickScan.Services;
using BizNext.Modules.QuickScan.ViewModels;
using ScanDevice.Services;

namespace BizNext.Modules.QuickScan;

/// <summary>Đăng ký trang cài đặt QuickScan với Shell.</summary>
public sealed class QuickScanSettingsProvider : IModuleSettingsProvider
{
    private readonly JsonApplicationSettingsStore _store;
    private readonly IScannerConfigStore _configStore;
    private ApplicationSettings _settings;
    private QuickScanSettingsView? _view;

    public event Action<ApplicationSettings>? SettingsChanged;

    public QuickScanSettingsProvider(
        ApplicationSettings settings,
        JsonApplicationSettingsStore store,
        IScannerConfigStore configStore)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(configStore);
        _settings = settings;
        _store = store;
        _configStore = configStore;
    }

    public string ModuleId => "biznext.module.quickscan";

    public string Title => "QuickScan";

    public object CreateView()
    {
        var scanners = LoadConfiguredScanners();
        _view = new QuickScanSettingsView(_settings, scanners);
        return _view;
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        if (_view is null)
        {
            throw new InvalidOperationException("Trang cài đặt QuickScan chưa được mở.");
        }

        if (!_view.TryBuildSettings(out var settings, out var error))
        {
            throw new InvalidOperationException(error ?? "Cài đặt QuickScan không hợp lệ.");
        }

        await _store.SaveAsync(settings, cancellationToken);
        _settings = settings;
        SettingsChanged?.Invoke(settings);
    }

    private IReadOnlyList<ScannerOption> LoadConfiguredScanners()
    {
        try
        {
            // Tránh deadlock: CreateView chạy trên UI thread, không block trực tiếp
            // vào async continuation cần UI dispatcher.
            var config = Task.Run(() => _configStore.LoadAsync()).GetAwaiter().GetResult();
            return config.Profiles
                .Select(profile => new ScannerOption(
                    profile.DeviceId,
                    profile.Alias,
                    profile.Alias,
                    profile.Alias))
                .ToList();
        }
        catch (Exception exception) when (
            exception is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
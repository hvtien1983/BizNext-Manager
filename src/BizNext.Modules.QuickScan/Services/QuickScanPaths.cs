using System;
using System.IO;
using BizNext.Contracts;

namespace BizNext.Modules.QuickScan.Services;

public sealed class QuickScanPaths
{
    public string Root { get; }
    public bool UseFakeScanner { get; }

    public QuickScanPaths(IAppPaths appPaths, bool useFakeScanner = false, string? overrideRoot = null)
    {
        ArgumentNullException.ThrowIfNull(appPaths);
        UseFakeScanner = useFakeScanner;

        var envRoot = Environment.GetEnvironmentVariable("BIZNEXT_QUICKSCAN_ROOT");
        var chosen = !string.IsNullOrWhiteSpace(overrideRoot)
            ? overrideRoot
            : (!string.IsNullOrWhiteSpace(envRoot) ? envRoot : appPaths.LegacyQuickScanDirectory);

        Root = Path.GetFullPath(chosen);
    }

    public string AppSettingsPath =>
        Path.Combine(Root, UseFakeScanner ? "app-settings.fake.json" : "app-settings.json");

    public string ScannerConfigPath =>
        Path.Combine(Root, UseFakeScanner ? "scanner-config.fake.json" : "scanner-config.json");

    public string ScansDirectory => Path.Combine(Root, "scans");

    public string StorageDirectory => Path.Combine(Root, "storage");

    public string LibraryPath => Path.Combine(StorageDirectory, "library.json");

    public string DefaultPdfDirectory => Path.Combine(StorageDirectory, "pdfs");
}

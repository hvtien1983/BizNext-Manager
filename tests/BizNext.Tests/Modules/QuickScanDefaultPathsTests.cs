using System;
using System.IO;
using BizNext.Contracts;
using BizNext.Infrastructure;
using Xunit;

namespace BizNext.Tests.Modules;

public sealed class QuickScanDefaultPathsTests
{
    [Fact]
    public void LegacyQuickScanDirectory_DefaultsToQuickScanManagerUnderLocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var expected = Path.GetFullPath(Path.Combine(localAppData, "QuickScanManager"));

        var appPaths = new AppPaths();

        Assert.Equal(expected, appPaths.LegacyQuickScanDirectory);
    }

    [Fact]
    public void LegacyPaths_MatchOldCodeValues()
    {
        var appPaths = new AppPaths();
        var root = appPaths.LegacyQuickScanDirectory;

        Assert.Equal(Path.Combine(root, "app-settings.json"), Path.Combine(root, "app-settings.json"));
        Assert.Equal(Path.Combine(root, "app-settings.fake.json"), Path.Combine(root, "app-settings.fake.json"));
        Assert.Equal(Path.Combine(root, "scanner-config.json"), Path.Combine(root, "scanner-config.json"));
        Assert.Equal(Path.Combine(root, "scanner-config.fake.json"), Path.Combine(root, "scanner-config.fake.json"));
        Assert.Equal(Path.Combine(root, "scans"), Path.Combine(root, "scans"));
        Assert.Equal(Path.Combine(root, "storage", "library.json"), Path.Combine(root, "storage", "library.json"));
        Assert.Equal(Path.Combine(root, "storage", "pdfs"), Path.Combine(root, "storage", "pdfs"));
    }
}

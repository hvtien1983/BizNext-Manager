using System.IO;
using BizNext.Contracts;
using BizNext.Infrastructure;
using BizNext.Infrastructure.Settings;
using BizNext.Infrastructure.Storage;
using BizNext.Tests.TestSupport;
using Xunit;

namespace BizNext.Tests.Infrastructure;

public sealed class ShellSettingsStoreTests
{
    [Fact]
    public async Task DefaultPath_EqualsAppPathsShellSettingsFile()
    {
        using var temp = new TemporaryDirectory();
        var appPaths = new AppPaths(temp.Path);
        var store = new ShellSettingsStore(appPaths, new JsonFileStorage());

        var settings = new ShellSettings { LastSelectedModuleId = "test-module" };
        await store.SaveAsync(settings);
        var loaded = await store.LoadAsync();

        Assert.Equal("test-module", loaded.LastSelectedModuleId);
        Assert.True(File.Exists(appPaths.ShellSettingsFile));
    }

    [Fact]
    public void ShellSettingsFile_IsUnderBizNextManagerDirectory()
    {
        using var temp = new TemporaryDirectory();
        var appPaths = new AppPaths(temp.Path);

        Assert.Contains("BizNext-Manager", appPaths.ShellSettingsFile);
        Assert.EndsWith("shell-settings.json", appPaths.ShellSettingsFile);
        Assert.Equal(Path.Combine(appPaths.Root, "shell-settings.json"), appPaths.ShellSettingsFile);
    }

    [Fact]
    public async Task LoadAndSave_WorksWithAppPaths()
    {
        using var temp = new TemporaryDirectory();
        var appPaths = new AppPaths(temp.Path);
        var store = new ShellSettingsStore(appPaths, new JsonFileStorage());

        var settings = new ShellSettings { LastSelectedModuleId = "test-module" };
        await store.SaveAsync(settings);
        var loaded = await store.LoadAsync();

        Assert.Equal("test-module", loaded.LastSelectedModuleId);
        Assert.True(File.Exists(appPaths.ShellSettingsFile));
    }
}
using System;
using System.IO;
using BizNext.Contracts;
using BizNext.Infrastructure;
using BizNext.Tests.TestSupport;
using Xunit;

namespace BizNext.Tests.Infrastructure;

public sealed class AppPathsTests
{
    [Fact]
    public void DefaultConstructor_UsesLocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var expectedRoot = Path.GetFullPath(Path.Combine(localAppData, "BizNext-Manager"));
        var expectedLegacy = Path.GetFullPath(Path.Combine(localAppData, "QuickScanManager"));

        var appPaths = new AppPaths();

        Assert.Equal(expectedRoot, appPaths.Root);
        Assert.Equal(expectedLegacy, appPaths.LegacyQuickScanDirectory);
    }

    [Fact]
    public void ConstructorWithRoot_SetsPathsCorrectly()
    {
        using var temp = new TemporaryDirectory();
        var appPaths = new AppPaths(temp.Path);

        Assert.Equal(Path.GetFullPath(Path.Combine(temp.Path, "BizNext-Manager")), appPaths.Root);
        Assert.Equal(Path.Combine(appPaths.Root, "shell-settings.json"), appPaths.ShellSettingsFile);
        Assert.Equal(Path.Combine(appPaths.Root, "users"), appPaths.UsersDirectory);
        Assert.Equal(Path.Combine(appPaths.Root, "packages"), appPaths.PackagesDirectory);
        Assert.Equal(Path.Combine(appPaths.Root, "themes"), appPaths.ThemesDirectory);
        Assert.Equal(Path.Combine(appPaths.Root, "cache"), appPaths.CacheDirectory);
        Assert.Equal(Path.Combine(appPaths.Root, "logs"), appPaths.LogsDirectory);
        Assert.Equal(Path.GetFullPath(Path.Combine(temp.Path, "QuickScanManager")), appPaths.LegacyQuickScanDirectory);
    }

    [Fact]
    public void Constructor_DoesNotCreateDirectories()
    {
        using var temp = new TemporaryDirectory();
        var nonExistentRoot = Path.Combine(temp.Path, "nonexistent");
        var appPaths = new AppPaths(nonExistentRoot);

        Assert.False(Directory.Exists(appPaths.Root));
        Assert.False(Directory.Exists(appPaths.UsersDirectory));
        Assert.False(Directory.Exists(appPaths.PackagesDirectory));
        Assert.False(Directory.Exists(appPaths.ThemesDirectory));
        Assert.False(Directory.Exists(appPaths.CacheDirectory));
        Assert.False(Directory.Exists(appPaths.LogsDirectory));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void GetUserDirectory_EmptyOrWhitespace_Throws(string userKey)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetUserDirectory(userKey));
    }

    [Fact]
    public void GetUserDirectory_Null_Throws()
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentNullException>(() => appPaths.GetUserDirectory(null!));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    public void GetUserDirectory_DotSegments_Throws(string userKey)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetUserDirectory(userKey));
    }

    [Theory]
    [InlineData("user.")]
    [InlineData("user ")]
    public void GetUserDirectory_EndsWithDotOrSpace_Throws(string userKey)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetUserDirectory(userKey));
    }

    [Theory]
    [InlineData("user<")]
    [InlineData("user>")]
    [InlineData("user:")]
    [InlineData("user\"")]
    [InlineData("user|")]
    [InlineData("user?")]
    [InlineData("user*")]
    [InlineData("user\\")]
    [InlineData("user/")]
    public void GetUserDirectory_InvalidChars_Throws(string userKey)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetUserDirectory(userKey));
    }

    [Fact]
    public void GetUserDirectory_ValidKey_ReturnsCorrectPath()
    {
        using var temp = new TemporaryDirectory();
        var appPaths = new AppPaths(temp.Path);
        var expected = Path.Combine(appPaths.UsersDirectory, "user123");

        var result = appPaths.GetUserDirectory("user123");

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void GetModuleDirectory_EmptyOrWhitespace_Throws(string moduleId)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetModuleDirectory(moduleId));
    }

    [Fact]
    public void GetModuleDirectory_Null_Throws()
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentNullException>(() => appPaths.GetModuleDirectory(null!));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    public void GetModuleDirectory_DotSegments_Throws(string moduleId)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetModuleDirectory(moduleId));
    }

    [Theory]
    [InlineData("module.")]
    [InlineData("module ")]
    public void GetModuleDirectory_EndsWithDotOrSpace_Throws(string moduleId)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetModuleDirectory(moduleId));
    }

    [Theory]
    [InlineData("module<")]
    [InlineData("module>")]
    [InlineData("module:")]
    [InlineData("module\"")]
    [InlineData("module|")]
    [InlineData("module?")]
    [InlineData("module*")]
    [InlineData("module\\")]
    [InlineData("module/")]
    public void GetModuleDirectory_InvalidChars_Throws(string moduleId)
    {
        var appPaths = new AppPaths();
        Assert.Throws<ArgumentException>(() => appPaths.GetModuleDirectory(moduleId));
    }

    [Fact]
    public void GetModuleDirectory_ValidId_ReturnsCorrectPath()
    {
        using var temp = new TemporaryDirectory();
        var appPaths = new AppPaths(temp.Path);
        var expected = Path.Combine(appPaths.PackagesDirectory, "notes");

        var result = appPaths.GetModuleDirectory("notes");

        Assert.Equal(expected, result);
    }
}
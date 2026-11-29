using System.IO;
using System.Reflection;
using BizNext.Contracts;
using BizNext.Contracts.Settings;
using BizNext.Contracts.Widgets;

namespace BizNext.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void ContractsExposeNonWpfViewContracts()
    {
        var moduleView = typeof(IBizNextModule).GetMethod("CreateView", BindingFlags.Public | BindingFlags.Instance);
        var settingsView = typeof(IModuleSettingsProvider).GetMethod("CreateView", BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(moduleView);
        Assert.NotNull(settingsView);
        Assert.Equal(typeof(object), moduleView!.ReturnType);
        Assert.Equal(typeof(object), settingsView!.ReturnType);

        var widgetView = typeof(IWidget).GetProperty(nameof(IWidget.View));
        Assert.NotNull(widgetView);
        Assert.Equal(typeof(object), widgetView!.PropertyType);
    }

    [Fact]
    public void ModulesDoNotReferenceDesignSystemOrShell()
    {
        foreach (var project in EnumerateProjects("src", "BizNext.Modules."))
        {
            var text = File.ReadAllText(project);
            Assert.DoesNotContain("BizNext.DesignSystem", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("BizNext.Shell", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void InfrastructureDoesNotUseWpf()
    {
        var project = FindRepoRoot()
            .GetFiles("BizNext.Infrastructure.csproj", SearchOption.AllDirectories)
            .Single();

        Assert.DoesNotContain("<UseWPF>true</UseWPF>", File.ReadAllText(project.FullName), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void QuickScanDoesNotUseSharedStaticResource()
    {
        var directory = FindRepoRoot()
            .GetDirectories("BizNext.Modules.QuickScan", SearchOption.AllDirectories)
            .Single();

        foreach (var xaml in directory.GetFiles("*.xaml", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(xaml.FullName);
            Assert.DoesNotContain("StaticResource Fluent.", text, StringComparison.Ordinal);
            Assert.DoesNotContain("StaticResource SectionCard", text, StringComparison.Ordinal);
            Assert.DoesNotContain("StaticResource FieldLabel", text, StringComparison.Ordinal);
            Assert.DoesNotContain("StaticResource InputTextBox", text, StringComparison.Ordinal);
        }
    }

    private static IEnumerable<string> EnumerateProjects(string relativeDirectory, string prefix)
    {
        var directory = Path.Combine(FindRepoRoot().FullName, relativeDirectory);
        return Directory
            .GetDirectories(directory, prefix + "*")
            .SelectMany(dir => Directory.GetFiles(dir, "*.csproj"));
    }

    private static DirectoryInfo FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BizNext-Manager.sln")))
        {
            directory = directory.Parent;
        }

        return directory ?? throw new InvalidOperationException("Repository root not found.");
    }
}
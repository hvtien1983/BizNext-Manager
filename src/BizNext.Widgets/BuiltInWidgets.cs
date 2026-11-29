using System.Reflection;
using System.Windows;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Modules;
using BizNext.Widgets;
using Material.Icons;
using Material.Icons.WPF;

namespace BizNext.Widgets;

/// <summary>Widget chuẩn do Shell cung cấp và provider tương ứng.</summary>
public static class BuiltInWidgets
{
    private static readonly Assembly ShellAssembly = typeof(BuiltInWidgets).Assembly;

    internal static readonly WidgetDescriptor Clock = WidgetManifestReader.ReadEmbedded(
        ShellAssembly,
        "BizNext.Widgets.Widgets.Clock.widget.xml");

    internal static readonly WidgetDescriptor Shortcuts = WidgetManifestReader.ReadEmbedded(
        ShellAssembly,
        "BizNext.Widgets.Widgets.Shortcuts.widget.xml");

    internal static readonly WidgetDescriptor Greeting = WidgetManifestReader.ReadEmbedded(
        ShellAssembly,
        "BizNext.Widgets.Widgets.Greeting.widget.xml");

    public static IReadOnlyList<WidgetDescriptor> Descriptors { get; } =
        [Clock, Shortcuts, Greeting];

    internal static MaterialIcon IconFor(string kind) => new()
    {
        Kind = kind switch
        {
            "clock" => MaterialIconKind.ClockOutline,
            "shortcuts" => MaterialIconKind.FlashOutline,
            "greeting" => MaterialIconKind.HandWaveOutline,
            _ => MaterialIconKind.ViewDashboardOutline
        },
        Width = 18,
        Height = 18,
        VerticalAlignment = VerticalAlignment.Center
    };
}

public sealed class ClockWidgetProvider(TimeProvider timeProvider) : IWidgetProvider
{
    public string WidgetId => BuiltInWidgets.Clock.Id;

    public IWidget Create(WidgetInstance instance) =>
        new ClockWidget(instance, BuiltInWidgets.Clock, timeProvider);
}

public sealed class GreetingWidgetProvider(TimeProvider timeProvider) : IWidgetProvider
{
    public string WidgetId => BuiltInWidgets.Greeting.Id;

    public IWidget Create(WidgetInstance instance) =>
        new GreetingWidget(instance, BuiltInWidgets.Greeting, timeProvider);
}

public sealed class ModuleShortcutsWidgetProvider(
    ModuleCatalog catalog,
    ModuleNavigationService navigation) : IWidgetProvider
{
    public string WidgetId => BuiltInWidgets.Shortcuts.Id;

    public IWidget Create(WidgetInstance instance) =>
        new ModuleShortcutsWidget(instance, BuiltInWidgets.Shortcuts, catalog, navigation);
}
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Modules;

namespace BizNext.Shell.Widgets;

/// <summary>Widget chuẩn do Shell cung cấp và provider tương ứng.</summary>
internal static class BuiltInWidgets
{
    internal static readonly WidgetDescriptor Clock = new(
        "widget.clock",
        "Đồng hồ",
        "clock",
        string.Empty,
        [WidgetSize.Small, WidgetSize.Wide, WidgetSize.Large],
        WidgetOwnerKind.Standalone,
        WidgetSize.Small,
        WidgetSize.Large);

    internal static readonly WidgetDescriptor Shortcuts = new(
        "widget.shortcuts",
        "Lối tắt tiện ích",
        "shortcuts",
        string.Empty,
        [WidgetSize.Small, WidgetSize.Wide],
        WidgetOwnerKind.Standalone,
        WidgetSize.Small,
        WidgetSize.Wide);

    internal static readonly WidgetDescriptor Greeting = new(
        "widget.greeting",
        "Chào & ngày",
        "greeting",
        string.Empty,
        [WidgetSize.Small, WidgetSize.Wide],
        WidgetOwnerKind.Standalone,
        WidgetSize.Small,
        WidgetSize.Wide);

    internal static IReadOnlyList<WidgetDescriptor> Descriptors { get; } =
        [Clock, Shortcuts, Greeting];

    internal static string IconFor(string kind) =>
        kind switch
        {
            "clock" => "🕘",
            "shortcuts" => "⚡",
            "greeting" => "👋",
            _ => "▦"
        };
}

internal sealed class ClockWidgetProvider(TimeProvider timeProvider) : IWidgetProvider
{
    public string WidgetId => BuiltInWidgets.Clock.Id;

    public IWidget Create(WidgetInstance instance) =>
        new ClockWidget(instance, BuiltInWidgets.Clock, timeProvider);
}

internal sealed class GreetingWidgetProvider(TimeProvider timeProvider) : IWidgetProvider
{
    public string WidgetId => BuiltInWidgets.Greeting.Id;

    public IWidget Create(WidgetInstance instance) =>
        new GreetingWidget(instance, BuiltInWidgets.Greeting, timeProvider);
}

internal sealed class ModuleShortcutsWidgetProvider(
    ModuleCatalog catalog,
    ModuleNavigationService navigation) : IWidgetProvider
{
    public string WidgetId => BuiltInWidgets.Shortcuts.Id;

    public IWidget Create(WidgetInstance instance) =>
        new ModuleShortcutsWidget(instance, BuiltInWidgets.Shortcuts, catalog, navigation);
}
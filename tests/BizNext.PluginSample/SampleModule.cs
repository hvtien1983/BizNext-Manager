using System.Windows.Controls;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;

namespace BizNext.PluginSample;

public sealed class SampleModule : IBizNextModule
{
    public BizNextModuleMetadata Metadata { get; } = new(
        "plugin.sample",
        "Plugin Sample",
        "Module mẫu drop-in chỉ tham chiếu Contracts.",
        "Sample")
    {
        Icon = "Puzzle",
        Order = 99
    };

    public object CreateView() => new TextBlock { Text = Metadata.Name };

    public IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; } = [];

    public IWidgetProvider? CreateWidgetProvider(string widgetId) => null;
}
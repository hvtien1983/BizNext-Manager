using System.Windows;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;

namespace BizNext.Tests.TestSupport;

internal sealed class TestModule(string id, int order = 0) : IBizNextModule
{
    public BizNextModuleMetadata Metadata { get; } = new(id, id, "Test module", "Tests")
    {
        Order = order
    };

    public FrameworkElement CreateView() => new System.Windows.Controls.TextBlock { Text = Metadata.Name };

    public IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; } = [];

    public IWidgetProvider? CreateWidgetProvider(string widgetId) => null;
}
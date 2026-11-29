using System.Windows;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;

namespace BizNext.Contracts;

public interface IBizNextModule
{
    BizNextModuleMetadata Metadata { get; }

    FrameworkElement CreateView();

    IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; }

    IWidgetProvider? CreateWidgetProvider(string widgetId);
}

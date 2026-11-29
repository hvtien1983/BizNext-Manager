using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using BizNext.Contracts.Widgets;
using BizNext.Widgets;

namespace BizNext.Tests.Widgets;

public sealed class WidgetTileTests
{
    [Fact]
    public void MinMaxButtonTogglesBetweenDefaultAndMax()
    {
        RunSta(() =>
        {
            var descriptor = new WidgetDescriptor(
                "widget.test",
                "Test",
                "test",
                "module",
                WidgetSize.Small,
                [WidgetSize.Small, WidgetSize.Wide],
                minSize: WidgetSize.Small,
                maxSize: WidgetSize.Wide);
            var instance = new WidgetInstance(
                "i-1",
                descriptor.Id,
                0,
                0,
                WidgetSize.Small,
                new Dictionary<string, string>());
            var tile = new WidgetTile(instance, descriptor);
            WidgetSize? requested = null;
            tile.ResizeRequested += (_, size) => requested = size;

            Layout(tile);

            var button = FindVisualChildren<Button>(tile)
                .First(candidate => AutomationProperties.GetName(candidate) == "Min/Max");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(WidgetSize.Wide, requested);
        });
    }

    private static void Layout(FrameworkElement element)
    {
        element.Width = 300;
        element.Height = 300;
        element.Measure(new Size(300, 300));
        element.Arrange(new Rect(0, 0, 300, 300));
        element.UpdateLayout();
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in FindVisualChildren<T>(child))
            {
                yield return nested;
            }
        }
    }

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                error = exception;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            throw new InvalidOperationException("Widget tile test failed.", error);
        }
    }
}
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Storage;
using BizNext.Widgets;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Widgets;

[Trait("Category", "Desktop")]
public sealed class DashboardViewAutomationTests
{
    [Fact]
    public void AddWidgetButtonsCreateTilesWithoutReparentingError()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var temp = new TemporaryDirectory();
                var registry = new WidgetRegistry(BuiltInWidgets.Descriptors);
                var catalog = new ModuleCatalog([]);
                var navigation = new ModuleNavigationService(catalog);
                var providers = new WidgetProviderRegistry(
                [
                    new ClockWidgetProvider(TimeProvider.System),
                    new GreetingWidgetProvider(TimeProvider.System),
                    new ModuleShortcutsWidgetProvider(catalog, navigation)
                ]);
                var host = new WidgetHost(providers, registry);
                var service = new DashboardLayoutService(registry);
                var store = new DashboardLayoutStore(
                    new JsonFileStorage(),
                    Path.Combine(temp.Path, "dashboard-layout.json"));
                var view = new DashboardView(registry, providers, service, host, store);

                Layout(view);
                view.Activate();
                view.Render();
                Layout(view);

                Assert.True(service.Add(BuiltInWidgets.Clock.Id, BuiltInWidgets.Clock.DefaultSize).Success);
                view.Render();
                Layout(view);
                Assert.Equal(WidgetCardState.Content, host.GetState(service.Instances[0].InstanceId));

                Assert.True(service.Add(BuiltInWidgets.Shortcuts.Id, BuiltInWidgets.Shortcuts.DefaultSize).Success);
                view.Render();
                Layout(view);

                Assert.Equal(2, service.Instances.Count);
                Assert.Equal(2, host.TileCount);

                var tiles = FindVisualChildren<WidgetTile>(view).ToList();
                ClickToolButton(tiles[^1], "Min/Max");
                Assert.Equal(new WidgetSize(3, 4), service.Instances[^1].Size);
                ClickToolButton(tiles[^1], "Min/Max");
                Assert.Equal(new WidgetSize(2, 3), service.Instances[^1].Size);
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
            throw new InvalidOperationException("DashboardView automation test failed.", error);
        }
    }

    private static void Layout(FrameworkElement element)
    {
        element.Measure(new Size(1200, 800));
        element.Arrange(new Rect(0, 0, 1200, 800));
        element.UpdateLayout();
    }

    private static void ClickToolButton(WidgetTile tile, string automationName)
    {
        var button = FindVisualChildren<Button>(tile)
            .FirstOrDefault(candidate => AutomationProperties.GetName(candidate) == automationName)
            ?? throw new InvalidOperationException($"Tool button '{automationName}' was not found.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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
}
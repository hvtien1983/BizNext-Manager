using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Storage;
using BizNext.Infrastructure.Widgets;
using BizNext.Shell.Widgets;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Widgets;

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
                var view = new DashboardView(registry, service, host, store);
                ((Expander)view.FindName("WidgetLibraryPanel")!).IsExpanded = true;

                Layout(view);
                view.Activate();
                view.Render();
                Layout(view);

                var library = (ItemsControl)view.FindName("WidgetLibraryList")!;
                ClickFirstLibraryButton(library);
                Assert.Single(service.Instances);
                Assert.Equal(WidgetCardState.Content, host.GetState(service.Instances[0].InstanceId));

                Layout(view);
                ClickFirstLibraryButton(library);
                Assert.Equal(2, service.Instances.Count);

                Layout(view);
                Assert.Equal(2, host.TileCount);

                var tile = FindVisualChild<WidgetTile>(view)
                           ?? throw new InvalidOperationException("Widget tile was not found.");
                ClickToolButton(tile, "Di chuyển xuống");
                Assert.Equal(1, service.Instances[0].Row);

                ClickToolButton(tile, "Đổi kích thước");
                Assert.Equal(WidgetSize.Wide, service.Instances[0].Size);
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

    private static void ClickFirstLibraryButton(ItemsControl library)
    {
        if (library.Items.Count == 0)
        {
            throw new InvalidOperationException("Widget library has no buttons.");
        }

        var container = library.ItemContainerGenerator.ContainerFromItem(library.Items[0])
                        ?? throw new InvalidOperationException("Widget library container was not generated.");
        var button = FindVisualChild<Button>(container)
                     ?? throw new InvalidOperationException("Widget library button was not found.");
        if (button.Tag is not WidgetDescriptor)
        {
            throw new InvalidOperationException("Widget library button has no descriptor tag.");
        }

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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

    private static T? FindVisualChild<T>(DependencyObject root) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                return match;
            }

            var found = FindVisualChild<T>(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }
}
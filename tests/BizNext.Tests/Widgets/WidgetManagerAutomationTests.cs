using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Xunit;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Storage;
using BizNext.Widgets;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Widgets;

[Trait("Category", "Desktop")]
public sealed class WidgetManagerAutomationTests
{
    [Fact]
    public void ManagerAddUpdatesServiceAndPersistsLayout()
    {
        RunSta(() =>
        {
            using var temp = new TemporaryDirectory();
            var registry = new WidgetRegistry([BuiltInWidgets.Clock]);
            var providers = new WidgetProviderRegistry([new ClockWidgetProvider(TimeProvider.System)]);
            var service = new DashboardLayoutService(registry);
            var store = new DashboardLayoutStore(
                new JsonFileStorage(),
                Path.Combine(temp.Path, "dashboard-layout.json"));
            var window = new WidgetManagerWindow(registry, providers, service, store);

            window.Show();
            Layout(window);
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(window.Dispatcher));

            var add = FindVisualChildren<Button>(window)
                .FirstOrDefault(button => AutomationProperties.GetName(button) == "Thêm Đồng hồ")
                ?? throw new InvalidOperationException("Không tìm thấy nút thêm Đồng hồ.");
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            var status = (TextBlock)window.FindName("StatusText")!;
            var deadline = DateTime.UtcNow.AddSeconds(3);
            while (status.Text != "Đã lưu bố cục widget." && DateTime.UtcNow < deadline)
            {
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
                Thread.Sleep(20);
            }

            var instance = Assert.Single(service.Instances);
            Assert.Equal(BuiltInWidgets.Clock.Id, instance.WidgetId);
            Assert.Equal(BuiltInWidgets.Clock.DefaultSize, instance.Size);
            Assert.Equal("Đã lưu bố cục widget.", status.Text);
            window.Close();
        });
    }

    [Fact]
    public void ManagerListsEachInstanceSeparately()
    {
        RunSta(() =>
        {
            using var temp = new TemporaryDirectory();
            var registry = new WidgetRegistry([BuiltInWidgets.Clock]);
            var providers = new WidgetProviderRegistry([new ClockWidgetProvider(TimeProvider.System)]);
            var service = new DashboardLayoutService(registry);
            Assert.True(service.Add(BuiltInWidgets.Clock.Id, BuiltInWidgets.Clock.DefaultSize).Success);
            Assert.True(service.Add(BuiltInWidgets.Clock.Id, BuiltInWidgets.Clock.DefaultSize).Success);
            var store = new DashboardLayoutStore(
                new JsonFileStorage(),
                Path.Combine(temp.Path, "dashboard-layout.json"));
            var window = new WidgetManagerWindow(registry, providers, service, store);

            window.Show();
            Layout(window);
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(window.Dispatcher));

            var list = (ListView)window.FindName("WidgetList")!;
            Assert.Equal(2, list.Items.Count);
            window.Close();
        });
    }

    [Fact]
    public void SettingsWindowGeneratesTypedInputsAndSavesValues()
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
                parameters:
                [
                    new WidgetParam("content", WidgetParam.Text, "Hello"),
                    new WidgetParam("body", WidgetParam.TextArea, "Một dòng")
                ]);
            var instance = new WidgetInstance(
                "i-1",
                descriptor.Id,
                0,
                0,
                WidgetSize.Small,
                new Dictionary<string, string>());
            var window = new WidgetInstanceSettingsWindow(instance, descriptor);

            window.Loaded += (_, _) =>
            {
                var textBoxes = FindVisualChildren<TextBox>(window).ToList();
                Assert.Equal(2, textBoxes.Count);
                Assert.True(textBoxes[1].AcceptsReturn);
                textBoxes[0].Text = "Xin chào";
                textBoxes[1].Text = "Dòng 1\nDòng 2";
                var save = FindVisualChildren<Button>(window)
                    .First(button => button.Content as string == "Lưu");
                save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };

            window.ShowDialog();

            Assert.True(window.DialogResult);
            Assert.Equal("Xin chào", window.Settings["content"]);
            Assert.Equal("Dòng 1\nDòng 2", window.Settings["body"]);
        });
    }

    private static void Layout(FrameworkElement element)
    {
        if (element is Window window)
        {
            window.Width = 900;
            window.Height = 600;
            window.UpdateLayout();
            return;
        }

        element.Width = 900;
        element.Height = 600;
        element.Measure(new Size(900, 600));
        element.Arrange(new Rect(0, 0, 900, 600));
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
            throw new InvalidOperationException("Widget manager automation test failed.", error);
        }
    }
}
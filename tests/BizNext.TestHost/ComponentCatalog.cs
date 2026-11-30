using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Components;
using BizNext.DesignSystem.Utils;
using BizNext.Infrastructure;
using BizNext.Infrastructure.Local;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Storage;
using BizNext.Modules.Notes;
using BizNext.Modules.Notes.Core;
using BizNext.Modules.WeatherCalendar;
using BizNext.Shell;
using BizNext.Widgets;

namespace BizNext.TestHost;

internal sealed record PreviewComponent(
    string Group, string Name, string Description, Func<Window, FrameworkElement> CreatePreview)
{
    public string DisplayName => $"{Group} — {Name}";

    public override string ToString() => DisplayName;
}

internal static class ComponentCatalog
{
    public static IReadOnlyList<PreviewComponent> Create() =>
    [
        new("Module", "Ghi chú",
            "View module Ghi chú hiện tại; dùng storage tạm, không đọc dữ liệu thật.",
            _ => CreateNotesPreview()),
        new("Module", "Lịch & Thời tiết",
            "View module Lịch & Thời tiết hiện tại; chưa có dữ liệu hoặc nghiệp vụ.",
            _ => (FrameworkElement)new WeatherCalendarModule(TimeProvider.System).CreateView()),
        new("Shell", "Cài đặt Dashboard",
            "Mở hộp thoại cài đặt thật, không đọc hoặc lưu cấu hình ứng dụng.",
            owner => CreateSettingsPreview(owner)),
        new("Widgets", "Dashboard",
            "Dashboard widget thật với layout tạm; thêm/xóa/đổi Min/Max và mở quản lý widget.",
            _ => CreateDashboardPreview()),
        new("DesignSystem", "WidgetCard states",
            "Bốn trạng thái Loading/Content/Error/Locked của WidgetCard dùng chung.",
            _ => CreateWidgetCardPreview())
    ];

    private static FrameworkElement CreateWidgetCardPreview()
    {
        var panel = new StackPanel();
        var states = new[]
        {
            (WidgetCardState.Loading, "Đang tải dữ liệu…"),
            (WidgetCardState.Content, "Nội dung widget"),
            (WidgetCardState.Error, "Không tải được dữ liệu."),
            (WidgetCardState.Locked, "Widget không khả dụng.")
        };

        foreach (var (state, message) in states)
        {
            var card = new WidgetCard
            {
                Header = state.ToString(),
                Icon = "ViewDashboardOutline",
                State = state,
                Message = message,
                Content = new TextBlock { Text = "Nội dung", TextWrapping = TextWrapping.Wrap },
                Margin = new Thickness(0, 0, 0, 12),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            card.SetResourceReference(FrameworkElement.StyleProperty, "WidgetCard");
            panel.Children.Add(card);
        }

        return panel;
    }

    private static FrameworkElement CreateNotesPreview()
    {
        var dir = Path.Combine(
            Path.GetTempPath(),
            "BizNext-TestHost-Notes",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var storage = new ModuleStorage(new LocalDatabase(Path.Combine(dir, "data.db")));
        var service = new NotesService(storage);
        var module = new NotesModule(service);
        module.Activate();
        return (FrameworkElement)module.CreateView();
    }

    private static FrameworkElement CreateDashboardPreview()
    {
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
            Path.Combine(
                Path.GetTempPath(),
                "BizNext-TestHost",
                Guid.NewGuid().ToString("N"),
                "dashboard-layout.json"));
        var view = new DashboardView(registry, providers, service, host, store);
        view.Activate();
        return view;
    }

    private static FrameworkElement CreateSettingsPreview(Window owner)
    {
        var button = new Button
        {
            Content = "Mở cài đặt Dashboard",
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Padding = new Thickness(12, 6, 12, 6)
        };
        button.Click += (_, _) =>
        {
            var theme = ThemeManager.CurrentTheme == AppTheme.Dark
                ? ThemePreference.Dark
                : ThemePreference.Light;
            try
            {
                var dialog = new DashboardSettingsWindow(theme, SkinManager.CurrentSkin) { Owner = owner };
                dialog.ShowDialog();
            }
            catch (XamlParseException exception)
            {
                MessageBox.Show(owner, $"Không thể mở cài đặt Dashboard: {exception.GetBaseException().Message}",
                    "Lỗi tải giao diện", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        return button;
    }
}

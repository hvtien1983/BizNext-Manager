using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BizNext.Contracts.Widgets;

namespace BizNext.Widgets;

public partial class WidgetManagerWindow : Window
{
    private readonly WidgetRegistry _registry;
    private readonly WidgetProviderRegistry _providers;
    private readonly DashboardLayoutService _service;
    private readonly DashboardLayoutStore _store;
    private IReadOnlyList<WidgetManagerRow> _allRows = [];

    public WidgetManagerWindow(
        WidgetRegistry registry,
        WidgetProviderRegistry providers,
        DashboardLayoutService service,
        DashboardLayoutStore store)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(store);

        _registry = registry;
        _providers = providers;
        _service = service;
        _store = store;

        InitializeComponent();
        RefreshRows();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var query = SearchBox.Text.Trim();
        WidgetList.ItemsSource = string.IsNullOrEmpty(query)
            ? _allRows
            : _allRows.Where(row =>
                row.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                row.Display.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private async void AddRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: WidgetManagerRow row })
        {
            return;
        }

        if (row.Installed && row.Instance is not null)
        {
            var removed = _service.Remove(row.Instance.InstanceId);
            if (!removed.Success)
            {
                StatusText.Text = removed.Error ?? "Không xóa được widget.";
                return;
            }
        }
        else
        {
            var added = _service.Add(row.WidgetId, row.Descriptor.DefaultSize);
            if (!added.Success)
            {
                StatusText.Text = added.Error ?? "Không thêm được widget.";
                return;
            }
        }

        await SaveAsync();
        RefreshRows();
    }

    private async void Configure_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: WidgetManagerRow row } ||
            row.Instance is null)
        {
            return;
        }

        var dialog = new WidgetInstanceSettingsWindow(row.Instance, row.Descriptor)
        {
            Owner = this
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var result = _service.UpdateSettings(row.Instance.InstanceId, dialog.Settings);
        if (!result.Success)
        {
            StatusText.Text = result.Error ?? "Không lưu được cấu hình.";
            return;
        }

        await SaveAsync();
        StatusText.Text = "Đã lưu cấu hình widget.";
    }

    private void RefreshRows()
    {
        var rows = new List<WidgetManagerRow>();
        foreach (var descriptor in _registry.Descriptors)
        {
            var instances = _service.Instances
                .Where(instance => string.Equals(instance.WidgetId, descriptor.Id, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (instances.Count == 0)
            {
                rows.Add(new WidgetManagerRow(
                    descriptor,
                    instance: null,
                    instanceNumber: 0,
                    _providers.TryGet(descriptor.Id, out _)));
                continue;
            }

            for (var index = 0; index < instances.Count; index++)
            {
                rows.Add(new WidgetManagerRow(
                    descriptor,
                    instances[index],
                    index + 1,
                    _providers.TryGet(descriptor.Id, out _)));
            }
        }

        _allRows = rows
            .OrderByDescending(row => row.Installed)
            .ThenBy(row => row.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.InstanceNumber)
            .ToList()
            .AsReadOnly();
        ApplyFilter();
    }

    private async Task SaveAsync()
    {
        try
        {
            await _store.SaveAsync(new DashboardLayout(
                DashboardLayout.Empty.Version,
                _service.Instances));
            StatusText.Text = "Đã lưu bố cục widget.";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            StatusText.Text = $"Không lưu được bố cục. {exception.Message}";
        }
    }
}

internal sealed class WidgetManagerRow
{
    public WidgetManagerRow(
        WidgetDescriptor descriptor,
        WidgetInstance? instance,
        int instanceNumber,
        bool providerReady)
    {
        Descriptor = descriptor;
        Instance = instance;
        InstanceNumber = instanceNumber;
        ProviderReady = providerReady;
        Installed = instance is not null;
        Title = instance is null ? descriptor.Title : $"{descriptor.Title} ({instanceNumber})";
        ThumbSource = LoadThumb(descriptor.Thumb);
        Display = $"{DescribeOwner(descriptor)} · {descriptor.DefaultSize.Columns}x{descriptor.DefaultSize.Rows}" +
                  (instance is null ? " · Chưa thêm" : $" · Đã thêm {instance.Size.Columns}x{instance.Size.Rows}") +
                  (providerReady ? string.Empty : " · Thiếu provider");
    }

    public WidgetDescriptor Descriptor { get; }

    public WidgetInstance? Instance { get; }

    public bool ProviderReady { get; }

    public bool Installed { get; }

    public int InstanceNumber { get; }

    public string WidgetId => Descriptor.Id;

    public string Title { get; }

    public string Display { get; }

    public ImageSource? ThumbSource { get; }

    public bool AddVisibility => !Installed;

    public bool ConfigureVisibility => Installed;

    public bool RemoveVisibility => Installed;

    public string AddRemoveLabel => Installed ? "Xoá" : "Thêm";

    public string AddRemoveName => $"{AddRemoveLabel} {Title}";

    public string ConfigureName => $"Cài {Title}";

    private static ImageSource? LoadThumb(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            return new BitmapImage(new Uri(path, UriKind.Absolute));
        }
        catch (Exception exception) when (
            exception is IOException or UriFormatException or NotSupportedException)
        {
            return null;
        }
    }

    private static string DescribeOwner(WidgetDescriptor descriptor) =>
        descriptor.Owner == WidgetOwnerKind.Module && !string.IsNullOrWhiteSpace(descriptor.OwnerModuleId)
            ? descriptor.OwnerModuleId
            : "Standalone";
}

internal sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
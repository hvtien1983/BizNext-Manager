using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Widgets;
using BizNext.Infrastructure.Widgets;

namespace BizNext.Shell.Widgets;

/// <summary>
/// Home Dashboard: thư viện widget, lưới cố định và lưu/khôi phục bố cục.
/// Mọi thay đổi hợp lệ được ghi atomic; file hỏng không bị ghi đè.
/// </summary>
public sealed partial class DashboardView : UserControl
{
    private readonly WidgetRegistry _registry;
    private readonly DashboardLayoutService _service;
    private readonly WidgetHost _host;
    private readonly DashboardLayoutStore _store;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private bool _loaded;
    private bool _active;

    public DashboardView(
        WidgetRegistry registry,
        DashboardLayoutService service,
        WidgetHost host,
        DashboardLayoutStore store)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(store);

        _registry = registry;
        _service = service;
        _host = host;
        _store = store;

        InitializeComponent();
        _host.TileCreated += WireTile;
        Loaded += (_, _) => _ = LoadAsync();
    }

    internal bool IsActive => _active;

    public void Activate()
    {
        if (_active)
        {
            return;
        }

        _active = true;
        _host.ActivateAll();
    }

    public void Deactivate()
    {
        _active = false;
        _host.DeactivateAll();
    }

    internal void Render()
    {
        var instances = _service.Instances;
        WidgetGridHost.Content = _host.Render(instances);
        EmptyState.Visibility = instances.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateLibrary(instances);
        if (_active)
        {
            _host.ActivateAll();
        }
    }

    private async Task LoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        try
        {
            var layout = await _store.LoadAsync();
            _service.Replace(layout);
        }
        catch (Exception exception) when (
            exception is JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            ShowWarning(
                $"Không đọc được bố cục Dashboard. Đang dùng bố cục trống; hãy kiểm tra dashboard-layout.json. {exception.Message}");
            _service.Reset();
        }

        Render();
    }

    private void AddWidget_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: WidgetDescriptor descriptor })
        {
            return;
        }

        var size = descriptor.SupportedSizes.Count > 0 ? descriptor.SupportedSizes[0] : WidgetSize.Small;
        Change(() => _service.Add(descriptor.Id, size));
    }

    private void ResetLayout_Click(object sender, RoutedEventArgs e)
    {
        var owner = Window.GetWindow(this);
        var answer = MessageBox.Show(
            owner,
            "Khôi phục bố cục mặc định? Toàn bộ widget đã thêm sẽ bị xóa.",
            "Khôi phục bố cục",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Warning);
        if (answer != MessageBoxResult.OK)
        {
            return;
        }

        _service.Reset();
        ClearWarning();
        _ = SaveCoreAsync();
        Render();
    }

    private void Change(Func<DashboardLayoutChangeResult> change)
    {
        var result = change();
        if (!result.Success)
        {
            ShowWarning(result.Error ?? "Không thực hiện được thay đổi.");
            return;
        }

        ClearWarning();
        _ = SaveCoreAsync();
        Render();
    }

    private void WireTile(WidgetTile tile)
    {
        tile.DragEnded += (instance, position) => EndDrag(tile, instance, position);
        tile.ResizeRequested += instance => ResizeTile(instance);
        tile.RemoveRequested += instance => RemoveTile(instance);
    }

    private void EndDrag(WidgetTile tile, WidgetInstance instance, Point position)
    {
        if (WidgetGridHost.Content is not Grid grid || grid.ActualWidth <= 0)
        {
            return;
        }

        var point = tile.TranslatePoint(position, grid);
        var cellWidth = grid.ActualWidth / WidgetGridMetrics.Columns;
        const double cellHeight = 104;
        var column = (int)Math.Floor(point.X / cellWidth);
        var row = (int)Math.Floor(point.Y / cellHeight);
        Change(() => _service.Move(instance.InstanceId, row, column));
    }

    private void ResizeTile(WidgetInstance instance)
    {
        if (!_registry.TryGet(instance.WidgetId, out var descriptor) || descriptor.SupportedSizes.Count == 0)
        {
            return;
        }

        var sizes = descriptor.SupportedSizes;
        var current = 0;
        for (var index = 0; index < sizes.Count; index++)
        {
            if (sizes[index] == instance.Size)
            {
                current = index;
                break;
            }
        }

        var next = sizes[(current + 1) % sizes.Count];
        Change(() => _service.Resize(instance.InstanceId, next));
    }

    private void RemoveTile(WidgetInstance instance)
    {
        var owner = Window.GetWindow(this);
        var answer = MessageBox.Show(
            owner,
            $"Xóa widget '{instance.WidgetId}' khỏi Dashboard?",
            "Xóa widget",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Warning);
        if (answer == MessageBoxResult.OK)
        {
            Change(() => _service.Remove(instance.InstanceId));
        }
    }

    private void UpdateLibrary(IReadOnlyList<WidgetInstance> instances)
    {
        var placed = new HashSet<string>(instances.Select(item => item.WidgetId), StringComparer.OrdinalIgnoreCase);
        WidgetLibraryList.ItemsSource = _registry.Descriptors
            .Where(descriptor => !placed.Contains(descriptor.Id))
            .ToList();
    }

    private void ShowWarning(string message)
    {
        LayoutWarning.Text = message;
        LayoutWarning.Visibility = Visibility.Visible;
    }

    private void ClearWarning()
    {
        LayoutWarning.Text = string.Empty;
        LayoutWarning.Visibility = Visibility.Collapsed;
    }

    private async Task SaveCoreAsync()
    {
        await _saveLock.WaitAsync();
        try
        {
            await _store.SaveAsync(new Contracts.Widgets.DashboardLayout(1, _service.Instances));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException or JsonException)
        {
            ShowWarning($"Không lưu được bố cục Dashboard. {exception.Message}");
        }
        finally
        {
            _saveLock.Release();
        }
    }
}
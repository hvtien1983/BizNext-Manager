using BizNext.Contracts.Widgets;

namespace BizNext.Widgets;

/// <summary>Kết quả một thay đổi bố cục; lỗi dự kiến không ném ngoại lệ.</summary>
public sealed record DashboardLayoutChangeResult(bool Success, string? Error, WidgetInstance? Instance = null)
{
    public static DashboardLayoutChangeResult Ok(WidgetInstance instance) => new(true, null, instance);

    public static DashboardLayoutChangeResult Fail(string error) => new(false, error, null);
}

/// <summary>
/// Thao tác thuần trên bố cục Dashboard: thêm/xóa/di chuyển/đổi cỡ, chống va
/// chạm và tìm ô trống. Không phụ thuộc WPF để test được độc lập.
/// </summary>
public sealed class DashboardLayoutService
{
    private const int MaxRows = 100;

    private readonly WidgetRegistry _registry;
    private DashboardLayout _layout = DashboardLayout.Empty;

    public DashboardLayoutService(WidgetRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        _registry = registry;
        ColumnCount = WidgetGridMetrics.GetColumnCount(registry.Descriptors);
    }

    public int ColumnCount { get; }

    public IReadOnlyList<WidgetInstance> Instances => _layout.Instances;

    public int RowCount => WidgetGridMetrics.GetRowCount(_layout.Instances);

    public bool TryGet(string instanceId, out WidgetInstance instance)
    {
        foreach (var candidate in _layout.Instances)
        {
            if (string.Equals(candidate.InstanceId, instanceId, StringComparison.OrdinalIgnoreCase))
            {
                instance = candidate;
                return true;
            }
        }

        instance = null!;
        return false;
    }

    public void Replace(DashboardLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _layout = layout;
    }

    public DashboardLayoutChangeResult Add(string widgetId, WidgetSize size)
    {
        if (!_registry.TryGet(widgetId, out var descriptor))
        {
            return DashboardLayoutChangeResult.Fail($"Không tìm thấy widget '{widgetId}'.");
        }

        if (!IsSupported(descriptor, size))
        {
            return DashboardLayoutChangeResult.Fail(
                $"Widget '{descriptor.Title}' không hỗ trợ kích thước {size}.");
        }

        if (!FindFreeSlot(size, out var row, out var column))
        {
            return DashboardLayoutChangeResult.Fail("Không còn ô trống trên Dashboard.");
        }

        var instance = new WidgetInstance(
            Guid.NewGuid().ToString("N"),
            descriptor.Id,
            row,
            column,
            size,
            new Dictionary<string, string>());

        _layout = _layout with { Instances = [.._layout.Instances, instance] };
        return DashboardLayoutChangeResult.Ok(instance);
    }

    public DashboardLayoutChangeResult Remove(string instanceId)
    {
        if (!TryGet(instanceId, out var instance))
        {
            return DashboardLayoutChangeResult.Fail("Không tìm thấy widget cần xóa.");
        }

        _layout = _layout with
        {
            Instances = [.._layout.Instances.Where(item =>
                !string.Equals(item.InstanceId, instanceId, StringComparison.OrdinalIgnoreCase))]
        };
        return DashboardLayoutChangeResult.Ok(instance);
    }

    public DashboardLayoutChangeResult Move(string instanceId, int row, int column)
    {
        if (!TryGet(instanceId, out var instance))
        {
            return DashboardLayoutChangeResult.Fail("Không tìm thấy widget cần di chuyển.");
        }

        var (width, height) = WidgetGridMetrics.GetCellSize(instance.Size);
        if (!CanPlace(row, column, width, height, instanceId))
        {
            return DashboardLayoutChangeResult.Fail("Vị trí mới không hợp lệ hoặc bị chồng lấn.");
        }

        var moved = instance with { Row = row, Column = column };
        _layout = _layout with
        {
            Instances = [.._layout.Instances.Select(item =>
                string.Equals(item.InstanceId, instanceId, StringComparison.OrdinalIgnoreCase)
                    ? moved
                    : item)]
        };
        return DashboardLayoutChangeResult.Ok(moved);
    }

    public DashboardLayoutChangeResult Resize(string instanceId, WidgetSize size)
    {
        if (!TryGet(instanceId, out var instance))
        {
            return DashboardLayoutChangeResult.Fail("Không tìm thấy widget cần đổi cỡ.");
        }

        if (!_registry.TryGet(instance.WidgetId, out var descriptor) ||
            !IsSupported(descriptor, size))
        {
            return DashboardLayoutChangeResult.Fail($"Widget '{instance.WidgetId}' không hỗ trợ kích thước {size}.");
        }

        var (width, height) = WidgetGridMetrics.GetCellSize(size);
        if (!CanPlace(instance.Row, instance.Column, width, height, instanceId))
        {
            return DashboardLayoutChangeResult.Fail("Kích thước mới bị chồng lấn hoặc vượt lưới.");
        }

        var resized = instance with { Size = size };
        _layout = _layout with
        {
            Instances = [.._layout.Instances.Select(item =>
                string.Equals(item.InstanceId, instanceId, StringComparison.OrdinalIgnoreCase)
                    ? resized
                    : item)]
        };
        return DashboardLayoutChangeResult.Ok(resized);
    }

    public DashboardLayoutChangeResult UpdateSettings(
        string instanceId,
        IReadOnlyDictionary<string, string> settings)
    {
        if (!TryGet(instanceId, out var instance))
        {
            return DashboardLayoutChangeResult.Fail("Không tìm thấy widget cần cấu hình.");
        }

        ArgumentNullException.ThrowIfNull(settings);
        var updated = instance with { Settings = settings };
        _layout = _layout with
        {
            Instances = [.._layout.Instances.Select(item =>
                string.Equals(item.InstanceId, instanceId, StringComparison.OrdinalIgnoreCase)
                    ? updated
                    : item)]
        };
        return DashboardLayoutChangeResult.Ok(updated);
    }

    public void Reset() => _layout = DashboardLayout.Empty;

    private static bool IsSupported(WidgetDescriptor descriptor, WidgetSize size) =>
        size.IsWithin(descriptor.MinSize, descriptor.MaxSize) &&
        (descriptor.Resizable || descriptor.SupportedSizes.Contains(size));

    public bool CanPlace(int row, int column, int width, int height, string? ignoreInstanceId = null)
    {
        if (row < 0 || column < 0 || width <= 0 || height <= 0)
        {
            return false;
        }

        if (column + width > ColumnCount || row + height > MaxRows)
        {
            return false;
        }

        foreach (var instance in _layout.Instances)
        {
            if (ignoreInstanceId is not null &&
                string.Equals(instance.InstanceId, ignoreInstanceId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var (otherWidth, otherHeight) = WidgetGridMetrics.GetCellSize(instance.Size);
            var overlaps =
                row < instance.Row + otherHeight &&
                instance.Row < row + height &&
                column < instance.Column + otherWidth &&
                instance.Column < column + width;
            if (overlaps)
            {
                return false;
            }
        }

        return true;
    }

    public bool FindFreeSlot(WidgetSize size, out int row, out int column)
    {
        var (width, height) = WidgetGridMetrics.GetCellSize(size);
        for (row = 0; row + height <= MaxRows; row++)
        {
            for (column = 0; column + width <= ColumnCount; column++)
            {
                if (CanPlace(row, column, width, height))
                {
                    return true;
                }
            }
        }

        row = 0;
        column = 0;
        return false;
    }
}
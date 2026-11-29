using BizNext.Contracts.Widgets;

namespace BizNext.Widgets;

/// <summary>Kích thước lưới Dashboard: số cột động theo widget đã đăng ký.</summary>
public static class WidgetGridMetrics
{
    public const int MinColumns = 12;
    public const int MaxColumns = 12;
    public const double CellHeight = 104;

    public static int GetColumnCount(IEnumerable<WidgetDescriptor> descriptors)
    {
        ArgumentNullException.ThrowIfNull(descriptors);

        var max = MinColumns;
        foreach (var descriptor in descriptors)
        {
            max = Math.Max(max, descriptor.MaxSize.Columns);
        }

        return Math.Min(MaxColumns, max);
    }

    public static (int Width, int Height) GetCellSize(WidgetSize size) => (size.Columns, size.Rows);

    public static bool IsWithin(WidgetSize size, WidgetSize minSize, WidgetSize maxSize) =>
        size.IsWithin(minSize, maxSize);

    public static int GetRowCount(IEnumerable<WidgetInstance> instances)
    {
        ArgumentNullException.ThrowIfNull(instances);

        var maxRow = 0;
        foreach (var instance in instances)
        {
            maxRow = Math.Max(maxRow, instance.Row + instance.Size.Rows);
        }

        return maxRow;
    }
}
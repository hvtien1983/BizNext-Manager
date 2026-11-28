using BizNext.Contracts.Widgets;

namespace BizNext.Infrastructure.Widgets;

/// <summary>Kích thước lưới Dashboard cố định: 4 cột, mỗi ô là một đơn vị.</summary>
public static class WidgetGridMetrics
{
    public const int Columns = 4;

    public static (int Width, int Height) GetCellSize(WidgetSize size) =>
        size switch
        {
            WidgetSize.Small => (1, 1),
            WidgetSize.Wide => (2, 1),
            WidgetSize.Tall => (1, 2),
            WidgetSize.Large => (2, 2),
            _ => (1, 1)
        };

    public static bool IsWithin(WidgetSize size, WidgetSize minSize, WidgetSize maxSize)
    {
        var (width, height) = GetCellSize(size);
        var (minWidth, minHeight) = GetCellSize(minSize);
        var (maxWidth, maxHeight) = GetCellSize(maxSize);
        return width >= minWidth && height >= minHeight && width <= maxWidth && height <= maxHeight;
    }

    public static int GetRowCount(IEnumerable<WidgetInstance> instances)
    {
        ArgumentNullException.ThrowIfNull(instances);

        var maxRow = 0;
        foreach (var instance in instances)
        {
            var (_, height) = GetCellSize(instance.Size);
            maxRow = Math.Max(maxRow, instance.Row + height);
        }

        return maxRow;
    }
}
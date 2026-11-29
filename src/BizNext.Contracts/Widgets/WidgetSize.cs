namespace BizNext.Contracts.Widgets;

/// <summary>Kích thước widget theo số ô lưới Dashboard.</summary>
public readonly record struct WidgetSize(int Columns, int Rows)
{
    public static WidgetSize Small => new(1, 1);

    public static WidgetSize Wide => new(2, 1);

    public static WidgetSize Tall => new(1, 2);

    public static WidgetSize Large => new(2, 2);

    public bool IsWithin(WidgetSize min, WidgetSize max) =>
        Columns >= min.Columns &&
        Rows >= min.Rows &&
        Columns <= max.Columns &&
        Rows <= max.Rows;

    public override string ToString() => $"{Columns}x{Rows}";
}
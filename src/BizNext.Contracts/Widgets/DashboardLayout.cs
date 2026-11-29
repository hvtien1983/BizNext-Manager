namespace BizNext.Contracts.Widgets;

/// <summary>Bố cục Dashboard được lưu trữ.</summary>
public sealed record DashboardLayout(int Version, IReadOnlyList<WidgetInstance> Instances)
{
    public static DashboardLayout Empty { get; } = new(2, Array.Empty<WidgetInstance>());
}
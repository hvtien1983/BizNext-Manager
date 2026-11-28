namespace BizNext.Contracts.Widgets;

/// <summary>Một thể hiện widget đã đặt trên Dashboard.</summary>
public sealed record WidgetInstance(
    string InstanceId,
    string WidgetId,
    int Row,
    int Column,
    WidgetSize Size,
    IReadOnlyDictionary<string, string> Settings);
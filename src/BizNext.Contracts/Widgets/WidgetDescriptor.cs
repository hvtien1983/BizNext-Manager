namespace BizNext.Contracts.Widgets;

/// <summary>Mô tả một loại widget do module cung cấp.</summary>
public sealed record WidgetDescriptor(
    string Id,
    string Title,
    string Kind,
    string OwnerModuleId,
    IReadOnlyList<WidgetSize> SupportedSizes,
    WidgetOwnerKind Owner = WidgetOwnerKind.Module,
    WidgetSize MinSize = WidgetSize.Small,
    WidgetSize MaxSize = WidgetSize.Large);
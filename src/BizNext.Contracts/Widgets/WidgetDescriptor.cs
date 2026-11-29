namespace BizNext.Contracts.Widgets;

/// <summary>Mô tả một loại widget do module cung cấp.</summary>
public sealed record WidgetDescriptor
{
    public WidgetDescriptor(
        string id,
        string title,
        string kind,
        string ownerModuleId,
        WidgetSize defaultSize,
        IReadOnlyList<WidgetSize> supportedSizes,
        WidgetOwnerKind owner = WidgetOwnerKind.Module,
        WidgetSize? minSize = null,
        WidgetSize? maxSize = null,
        bool resizable = true,
        IReadOnlyList<WidgetParam>? parameters = null,
        string? thumb = null)
    {
        Id = id;
        Title = title;
        Kind = kind;
        OwnerModuleId = ownerModuleId;
        DefaultSize = defaultSize;
        SupportedSizes = supportedSizes;
        Owner = owner;
        MinSize = minSize ?? WidgetSize.Small;
        MaxSize = maxSize ?? WidgetSize.Large;
        Resizable = resizable;
        Parameters = parameters ?? [];
        Thumb = thumb;
    }

    public string Id { get; }

    public string Title { get; }

    public string Kind { get; }

    public string OwnerModuleId { get; }

    public WidgetSize DefaultSize { get; }

    public IReadOnlyList<WidgetSize> SupportedSizes { get; }

    public WidgetOwnerKind Owner { get; }

    public WidgetSize MinSize { get; }

    public WidgetSize MaxSize { get; }

    public bool Resizable { get; }

    public IReadOnlyList<WidgetParam> Parameters { get; }

    public string? Thumb { get; init; }
}
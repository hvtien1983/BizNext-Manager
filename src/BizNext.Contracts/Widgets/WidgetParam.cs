namespace BizNext.Contracts.Widgets;

/// <summary>Tham số cấu hình do widget khai báo trong manifest.</summary>
public sealed record WidgetParam(string Name, string Type, string Value, string? Selected = null)
{
    public const string Text = "text";

    public const string TextArea = "textarea";

    public const string Num = "num";

    public const string List = "list";

    public const string Logical = "logical";

    public IReadOnlyList<string> Options =>
        Type is List or Logical
            ? Value.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];
}
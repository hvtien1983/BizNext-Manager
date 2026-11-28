namespace BizNext.Contracts.Widgets;

/// <summary>
/// Nhà máy tạo widget cho một loại widget đã đăng ký. Một provider có thể tạo
/// nhiều instance độc lập; mỗi instance có vòng đời riêng do host quản lý.
/// </summary>
public interface IWidgetProvider
{
    string WidgetId { get; }

    IWidget Create(WidgetInstance instance);
}
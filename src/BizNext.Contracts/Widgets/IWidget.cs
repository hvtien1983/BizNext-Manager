namespace BizNext.Contracts.Widgets;

/// <summary>
/// Vòng đời một widget do module hoặc Shell cung cấp. Host chịu trách nhiệm gọi
/// Activate/Refresh/Deactivate/Dispose, cô lập lỗi và hủy tác vụ khi Home bị ẩn.
/// View là object để contract không phụ thuộc WPF; host WPF sẽ cast sang FrameworkElement.
/// </summary>
public interface IWidget : IDisposable
{
    WidgetDescriptor Descriptor { get; }

    object View { get; }

    Task ActivateAsync(CancellationToken cancellationToken = default);

    Task RefreshAsync(CancellationToken cancellationToken = default);

    void Deactivate();
}
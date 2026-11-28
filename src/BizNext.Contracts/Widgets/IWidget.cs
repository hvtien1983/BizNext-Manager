using System.Windows;

namespace BizNext.Contracts.Widgets;

/// <summary>
/// Vòng đời một widget do module hoặc Shell cung cấp. Host (2C) chịu trách
/// nhiệm gọi Activate/Refresh/Deactivate/Dispose, cô lập lỗi và hủy tác vụ
/// khi Home bị ẩn hoặc widget bị gỡ.
/// </summary>
public interface IWidget : IDisposable
{
    WidgetDescriptor Descriptor { get; }

    FrameworkElement View { get; }

    Task ActivateAsync(CancellationToken cancellationToken = default);

    Task RefreshAsync(CancellationToken cancellationToken = default);

    void Deactivate();
}
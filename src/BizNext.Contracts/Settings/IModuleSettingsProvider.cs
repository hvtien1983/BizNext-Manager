using System.Windows;

namespace BizNext.Contracts.Settings;

/// <summary>
/// Module đăng ký một trang cài đặt riêng. Shell hiển thị view trong cửa sổ
/// cài đặt chung và gọi SaveAsync khi người dùng bấm Lưu.
/// </summary>
public interface IModuleSettingsProvider
{
    string ModuleId { get; }

    string Title { get; }

    FrameworkElement CreateView();

    Task SaveAsync(CancellationToken cancellationToken = default);
}
namespace BizNext.Contracts;

/// <summary>
/// Vòng đời tùy chọn cho module. Module cũ không cần implement; host chỉ gọi
/// khi module hỗ trợ. Không thay thế <see cref="IBizNextModule.CreateView"/>.
/// </summary>
public interface IBizNextModuleLifecycle
{
    void Activate();

    void Deactivate();

    void Dispose();
}
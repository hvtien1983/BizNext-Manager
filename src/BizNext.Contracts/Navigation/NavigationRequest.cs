namespace BizNext.Contracts.Navigation;

/// <summary>
/// Yêu cầu điều hướng tới một module, kèm route và tham số tùy chọn. Dùng để
/// bọc điều hướng hiện có mà không phá <c>ModuleNavigationService.SelectModule</c>.
/// </summary>
public sealed record NavigationRequest(
    string ModuleId,
    string? Route = null,
    IReadOnlyDictionary<string, string>? Parameters = null);
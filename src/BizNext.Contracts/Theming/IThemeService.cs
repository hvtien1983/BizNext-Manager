using BizNext.Contracts.Models;

namespace BizNext.Contracts.Theming;

/// <summary>Dịch vụ theme của Shell (bọc ThemeManager). Module không dùng trực tiếp.</summary>
public interface IThemeService
{
    ThemePreference Current { get; }

    event Action<ThemePreference>? ThemeChanged;

    void Apply(ThemePreference preference);
}
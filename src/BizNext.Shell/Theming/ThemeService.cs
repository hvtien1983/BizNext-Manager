using BizNext.Contracts.Models;
using BizNext.Contracts.Theming;
using BizNext.DesignSystem.Utils;

namespace BizNext.Shell.Theming;

/// <summary>Bọc <see cref="ThemeManager"/>; ánh xạ System sang Light/Dark theo Windows.</summary>
public sealed class ThemeService : IThemeService
{
    public ThemePreference Current { get; private set; } = ThemePreference.Light;

    public event Action<ThemePreference>? ThemeChanged;

    public void Apply(ThemePreference preference)
    {
        var useDark = preference switch
        {
            ThemePreference.Dark => true,
            ThemePreference.HighContrast => true,
            ThemePreference.Light => false,
            _ => App.IsSystemUsingDarkTheme()
        };

        ThemeManager.SetTheme(preference switch
        {
            ThemePreference.HighContrast => AppTheme.HighContrast,
            _ => useDark ? AppTheme.Dark : AppTheme.Light
        });
        Current = preference;
        ThemeChanged?.Invoke(preference);
    }
}
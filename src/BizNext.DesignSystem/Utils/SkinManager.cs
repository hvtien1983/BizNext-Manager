using System.Windows;
using BizNext.Contracts.Models;

namespace BizNext.DesignSystem.Utils;

public static class SkinManager
{
    private const string SkinDictionaryPrefix = "/Skins/";

    public static UiSkin CurrentSkin { get; private set; } = UiSkin.Fluent;

    public static IReadOnlyList<UiSkin> AvailableSkins { get; } =
    [
        UiSkin.Fluent,
        UiSkin.Modern,
        UiSkin.Compact,
        UiSkin.Glass
    ];

    public static bool TrySetSkin(UiSkin skin)
    {
        if (!Enum.IsDefined(skin))
        {
            return false;
        }

        Apply(skin);
        return true;
    }

    public static void SetSkin(UiSkin skin)
    {
        if (!Enum.IsDefined(skin))
        {
            throw new ArgumentOutOfRangeException(nameof(skin), skin, "Skin không hợp lệ.");
        }

        Apply(skin);
    }

    private static void Apply(UiSkin skin)
    {
        if (Application.Current is null)
        {
            CurrentSkin = skin;
            return;
        }

        var mergedDictionaries = Application.Current.Resources.MergedDictionaries;
        var existingSkin = mergedDictionaries
            .FirstOrDefault(d => d.Source?.OriginalString?.Contains(SkinDictionaryPrefix) == true);
        if (existingSkin is not null)
        {
            mergedDictionaries.Remove(existingSkin);
        }

        var uri = $"pack://application:,,,/BizNext.DesignSystem;component/Themes/Skins/{skin}.xaml";
        var skinDictionary = new ResourceDictionary { Source = new Uri(uri) };
        var theme = mergedDictionaries.FirstOrDefault(d =>
            (d.Source?.OriginalString?.Contains("DarkTheme") ?? false) ||
            (d.Source?.OriginalString?.Contains("LightTheme") ?? false) ||
            (d.Source?.OriginalString?.Contains("HighContrastTheme") ?? false));
        if (theme is not null && ThemeManager.CurrentTheme == AppTheme.HighContrast)
        {
            mergedDictionaries.Insert(mergedDictionaries.IndexOf(theme), skinDictionary);
        }
        else
        {
            mergedDictionaries.Add(skinDictionary);
        }

        CurrentSkin = skin;
    }
}
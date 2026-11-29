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

    public static void SetSkin(UiSkin skin)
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
        mergedDictionaries.Add(new ResourceDictionary { Source = new Uri(uri) });
        CurrentSkin = skin;
    }
}
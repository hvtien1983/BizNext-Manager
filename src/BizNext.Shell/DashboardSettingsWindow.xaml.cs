using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Models;

namespace BizNext.Shell;

public partial class DashboardSettingsWindow : Window
{
    public DashboardSettingsWindow(ThemePreference theme, UiSkin skin)
    {
        InitializeComponent();

        LightThemeOption.IsChecked = theme == ThemePreference.Light;
        DarkThemeOption.IsChecked = theme == ThemePreference.Dark;
        HighContrastThemeOption.IsChecked = theme == ThemePreference.HighContrast;
        SystemThemeOption.IsChecked = theme == ThemePreference.System;
        SkinOptions.SelectedIndex = (int)skin;
    }

    public ThemePreference? SelectedTheme { get; private set; }

    public UiSkin? SelectedSkin { get; private set; }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        var selectedOption = new[] { LightThemeOption, DarkThemeOption, HighContrastThemeOption, SystemThemeOption }
            .FirstOrDefault(option => option.IsChecked == true);
        if (selectedOption?.Tag is not ThemePreference theme)
        {
            MessageBox.Show(
                this,
                "Chọn một chủ đề giao diện trước khi lưu.",
                "Chưa chọn chủ đề",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        SelectedTheme = theme;
        if (SkinOptions.SelectedIndex < 0)
        {
            MessageBox.Show(
                this,
                "Chọn kiểu giao diện trước khi lưu.",
                "Chưa chọn kiểu giao diện",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        SelectedSkin = (UiSkin)SkinOptions.SelectedIndex;
        DialogResult = true;
    }
}

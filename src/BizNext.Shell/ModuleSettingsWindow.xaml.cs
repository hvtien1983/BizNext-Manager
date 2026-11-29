using System.Windows;
using BizNext.Contracts.Settings;

namespace BizNext.Shell;

public partial class ModuleSettingsWindow : Window
{
    private readonly IModuleSettingsProvider _provider;

    public ModuleSettingsWindow(IModuleSettingsProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        _provider = provider;
        InitializeComponent();
        Title = $"Cài đặt {provider.Title}";
        ModuleTitle.Text = provider.Title;
        SettingsHost.Content = provider.CreateView();
    }

    private async void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _provider.SaveAsync();
        }
        catch (Exception exception) when (
            exception is InvalidOperationException or
                System.IO.IOException or
                System.Security.SecurityException or
                UnauthorizedAccessException or
                ArgumentException)
        {
            MessageBox.Show(
                this,
                $"Không lưu được cài đặt {_provider.Title}. {exception.Message}",
                "Lỗi lưu cài đặt",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        DialogResult = true;
    }
}
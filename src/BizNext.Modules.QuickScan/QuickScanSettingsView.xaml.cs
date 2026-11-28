using System.IO;
using System.Windows;
using Microsoft.Win32;
using BizNext.Modules.QuickScan.Models;
using BizNext.Modules.QuickScan.ViewModels;

namespace BizNext.Modules.QuickScan;

public partial class QuickScanSettingsView : System.Windows.Controls.UserControl
{
    private readonly IReadOnlyList<ScannerOption> _configuredScanners;

    public QuickScanSettingsView(
        ApplicationSettings settings,
        IReadOnlyList<ScannerOption> configuredScanners)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(configuredScanners);
        InitializeComponent();

        _configuredScanners = configuredScanners;
        PdfDirectoryTextBox.Text = settings.DefaultPdfDirectory;
        DefaultScannerComboBox.ItemsSource = _configuredScanners;
        DefaultScannerComboBox.SelectedValue = settings.DefaultScannerDeviceId;
        AppendTimestampCheckBox.IsChecked = settings.AppendTimestampToPdfName;

        if (_configuredScanners.Count == 0)
        {
            ScannerHelpText.Text = "Chưa có máy scan được cấu hình. Hãy thêm bí danh cho máy scan trước.";
            DefaultScannerComboBox.IsEnabled = false;
        }
    }

    public bool TryBuildSettings(out ApplicationSettings settings, out string? error)
    {
        settings = null!;
        error = null;

        var directory = PdfDirectoryTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(directory))
        {
            error = "Chọn thư mục để lưu các file PDF.";
            return false;
        }

        try
        {
            directory = Path.GetFullPath(directory);
            Directory.CreateDirectory(directory);
        }
        catch (Exception exception) when (
            exception is ArgumentException or
                NotSupportedException or
                PathTooLongException or
                IOException or
                UnauthorizedAccessException)
        {
            error = $"Không thể sử dụng thư mục đã chọn. {exception.Message}";
            return false;
        }

        var selectedDeviceId = DefaultScannerComboBox.SelectedValue as string;
        if (selectedDeviceId is not null &&
            !_configuredScanners.Any(scanner =>
                string.Equals(scanner.DeviceId, selectedDeviceId, StringComparison.OrdinalIgnoreCase)))
        {
            error = "Máy scan mặc định không còn trong danh sách máy đã cấu hình.";
            return false;
        }

        settings = new ApplicationSettings
        {
            DefaultPdfDirectory = directory,
            DefaultScannerDeviceId = selectedDeviceId,
            AppendTimestampToPdfName = AppendTimestampCheckBox.IsChecked == true
        };
        return true;
    }

    private void BrowsePdfDirectory_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Chọn thư mục lưu PDF",
            InitialDirectory = Directory.Exists(PdfDirectoryTextBox.Text)
                ? PdfDirectoryTextBox.Text
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Multiselect = false
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            PdfDirectoryTextBox.Text = dialog.FolderName;
        }
    }
}
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Theming;
using BizNext.DesignSystem.Utils;
using BizNext.Infrastructure.Modules;
using BizNext.Infrastructure.Settings;
using BizNext.Widgets;

namespace BizNext.Shell;

public partial class MainWindow : Window
{
    private readonly ModuleCatalog _moduleCatalog;
    private readonly ModuleNavigationService _navigation;
    private readonly ModuleViewHost _viewHost;
    private readonly DashboardView _dashboardView;
    private readonly ModuleSettingsRegistry _settingsRegistry;
    private readonly IThemeService _themeService;
    private readonly ShellSettingsStore _settingsStore;
    private readonly ShellSettings _settings;
    private readonly string? _settingsLoadError;
    private bool _suppressSelection;
    private bool _lastNavigationSucceeded;

    public MainWindow(
        ModuleCatalog moduleCatalog,
        ModuleNavigationService navigation,
        ModuleViewHost viewHost,
        DashboardView dashboardView,
        ModuleSettingsRegistry settingsRegistry,
        IThemeService themeService,
        ShellSettingsStore settingsStore,
        ShellSettings settings,
        string? settingsLoadError)
    {
        ArgumentNullException.ThrowIfNull(moduleCatalog);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(viewHost);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(settings);
        InitializeComponent();
        ContentHost.Content = dashboardView;

        _moduleCatalog = moduleCatalog;
        _navigation = navigation;
        _viewHost = viewHost;
        _dashboardView = dashboardView;
        _settingsRegistry = settingsRegistry;
        _themeService = themeService;
        _navigation.SelectedModuleChanged += ShowModule;
        _settingsStore = settingsStore;
        _settings = settings;
        _settingsLoadError = settingsLoadError;

        // Data-driven navigation: sidebar và Dashboard sinh từ catalog.
        ShellNavigation.ItemsSource = _moduleCatalog.Modules;
        ShellNavigation.DashboardButton.Click += NavigationButton_Click;
        ShellNavigation.ModuleList.SelectionChanged += SidebarModuleList_SelectionChanged;
        ShellNavigation.SettingsActionButton.Click += OpenDashboardSettings_Click;

        Loaded += MainWindow_Loaded;
        Closed += (_, _) =>
        {
            _viewHost.DeactivateCurrent();
            _dashboardView.Deactivate();
            foreach (var module in _moduleCatalog.Modules)
            {
                if (module is IBizNextModuleLifecycle lifecycle)
                {
                    lifecycle.Deactivate();
                    lifecycle.Dispose();
                }
            }
        };
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (_settings.LastSelectedModuleId is { } moduleId &&
            _moduleCatalog.TryGetModule(moduleId, out _))
        {
            NavigateToModule(moduleId);
        }
        else
        {
            SetNavigationSelection(null);
            ShowDashboardContent();
        }

        if (_settingsLoadError is not null)
        {
            MessageBox.Show(
                this,
                _settingsLoadError,
                "Không đọc được cài đặt",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OpenDashboardSettings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new DashboardSettingsWindow(
            _settings.Theme ?? ThemePreference.Light,
            _settings.Skin ?? UiSkin.Fluent)
        {
            Owner = this
        };
        if (dialog.ShowDialog() == true && dialog.SelectedTheme is { } theme &&
            dialog.SelectedSkin is { } skin)
        {
            _themeService.Apply(theme);
            SkinManager.SetSkin(skin);
            _settings.Theme = theme;
            _settings.Skin = skin;
            _ = SaveSettingsAsync();
        }
    }

    private void OpenModuleSettings_Click(object sender, RoutedEventArgs e)
    {
        if (_navigation.SelectedModuleId is not { } moduleId ||
            !_settingsRegistry.TryGet(moduleId, out var provider))
        {
            return;
        }

        var dialog = new ModuleSettingsWindow(provider)
        {
            Owner = this
        };
        dialog.ShowDialog();
    }

    private void NavigationButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string target })
        {
            return;
        }

        if (string.Equals(target, "dashboard", StringComparison.OrdinalIgnoreCase))
        {
            ShowDashboard();
            PersistSelection(null);
        }
        else if (NavigateToModule(target))
        {
            PersistSelection(target);
        }
    }

    private void SidebarModuleList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelection)
        {
            return;
        }

        if (ShellNavigation.ModuleList.SelectedItem is IBizNextModule module &&
            NavigateToModule(module.Metadata.Id))
        {
            PersistSelection(module.Metadata.Id);
        }
    }

    private void PersistSelection(string? moduleId)
    {
        _settings.LastSelectedModuleId = moduleId;
        _ = SaveSettingsAsync();
    }

    private async Task SaveSettingsAsync()
    {
        try
        {
            await _settingsStore.SaveAsync(_settings);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowSettingsSaveError(exception);
        }
    }

    private bool NavigateToModule(string moduleId)
    {
        _ = _moduleCatalog.GetRequiredModule(moduleId);
        _navigation.SelectModule(moduleId);
        SetNavigationSelection(moduleId);
        return _lastNavigationSucceeded;
    }

    private void ShowModule(string? moduleId)
    {
        if (moduleId is null)
        {
            SetNavigationSelection(null);
            ShowDashboardContent();
            return;
        }

        _dashboardView.Deactivate();

        if (!_viewHost.TryGetView(moduleId, out var view, out var error) || view is null)
        {
            _lastNavigationSucceeded = false;
            ShowModuleError(moduleId, error);
            return;
        }

        var module = _moduleCatalog.GetRequiredModule(moduleId);
        ContentHost.Content = view;
        ModuleSettingsButton.Visibility = _settingsRegistry.TryGet(moduleId, out _)
            ? Visibility.Visible
            : Visibility.Collapsed;
        ShellPageTitle.Text = module.Metadata.Name;
        ShellPageSubtitle.Text = module.Metadata.Description;
        _lastNavigationSucceeded = true;
    }

    private void ShowDashboard()
    {
        _navigation.SelectModule(null);
        if (_navigation.SelectedModuleId is null)
        {
            SetNavigationSelection(null);
            ShowDashboardContent();
        }
    }

    private void ShowDashboardContent()
    {
        _viewHost.DeactivateCurrent();
        _dashboardView.Activate();
        ContentHost.Content = _dashboardView;
        ModuleSettingsButton.Visibility = Visibility.Collapsed;
        ShellPageTitle.Text = "Dashboard";
        ShellPageSubtitle.Text = "Tập trung các tiện ích bạn cần mỗi ngày.";
        _lastNavigationSucceeded = true;
    }

    private void ShowModuleError(string moduleId, Exception? error)
    {
        Trace.TraceError($"Không tạo được view cho module '{moduleId}': {error}");

        var card = new Border { Style = (Style)FindResource("SectionCard") };
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = "Không mở được tiện ích",
            FontSize = 18,
            FontWeight = FontWeights.Bold
        });
        panel.Children.Add(new TextBlock
        {
            Text = error?.Message ?? "Lỗi không xác định.",
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Brush)FindResource("TextMutedBrush")
        });

        var retry = new Button
        {
            Content = "Thử lại",
            Style = (Style)FindResource("PrimaryButton"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 16, 0, 0)
        };
        retry.Click += (_, _) => NavigateToModule(moduleId);
        panel.Children.Add(retry);

        card.Child = panel;
        ContentHost.Content = card;
        ShellPageTitle.Text = "Lỗi";
        ShellPageSubtitle.Text = "Tiện ích chưa mở được. Bạn có thể thử lại.";
    }

    private void SetNavigationSelection(string? moduleId)
    {
        _suppressSelection = true;
        ShellNavigation.DashboardButton.IsChecked = moduleId is null;
        ShellNavigation.SelectedItem = moduleId is null
            ? null
            : _moduleCatalog.Modules.FirstOrDefault(module =>
                string.Equals(module.Metadata.Id, moduleId, StringComparison.OrdinalIgnoreCase));
        _suppressSelection = false;
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!ShellNavigation.IsAutoResponsive)
        {
            return;
        }

        ShellNavigation.DisplayMode = ActualWidth >= 1200
            ? NavigationDisplayMode.Expanded
            : ActualWidth >= 800
                ? NavigationDisplayMode.Collapsed
                : NavigationDisplayMode.Hidden;
        SidebarToggleButton.Visibility = ShellNavigation.DisplayMode == NavigationDisplayMode.Hidden
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (ShellNavigation.DisplayMode != NavigationDisplayMode.Hidden)
        {
            SidebarBackdrop.Visibility = Visibility.Collapsed;
        }
    }

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        ShellNavigation.DisplayMode = NavigationDisplayMode.Expanded;
        ShellNavigation.IsOverlay = false;
        SidebarToggleButton.Visibility = Visibility.Collapsed;
    }

    private void CloseSidebar_Click(object sender, RoutedEventArgs e)
    {
        ShellNavigation.DisplayMode = NavigationDisplayMode.Hidden;
        SidebarBackdrop.Visibility = Visibility.Collapsed;
        SidebarToggleButton.Visibility = Visibility.Visible;
    }

    private void ShowSettingsSaveError(Exception exception)
    {
        MessageBox.Show(
            this,
            $"Không lưu được cài đặt BizNext Manager. {exception.Message}",
            "Lỗi lưu cài đặt",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
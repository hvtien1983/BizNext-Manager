using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using BizNext.Contracts.Models;
using BizNext.Contracts.Settings;
using BizNext.Contracts.Theming;
using BizNext.Infrastructure.Settings;

namespace BizNext.Shell;

public partial class ModuleSettingsWindow : Window
{
    private const string GeneralCategory = "general";

    private readonly ShellSettingsStore _settingsStore;
    private readonly ShellSettings _shellSettings;
    private readonly IThemeService _themeService;
    private readonly ModuleSettingsRegistry _registry;
    private readonly List<RadioButton> _themeOptions = [];
    private FrameworkElement? _generalView;

    public ModuleSettingsWindow(
        ShellSettingsStore settingsStore,
        ShellSettings shellSettings,
        IThemeService themeService,
        ModuleSettingsRegistry registry,
        string? initialModuleId = null)
    {
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(shellSettings);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(registry);

        _settingsStore = settingsStore;
        _shellSettings = shellSettings;
        _themeService = themeService;
        _registry = registry;

        InitializeComponent();
        CategoryList.Items.Add(new ListBoxItem
        {
            Content = "Chung",
            Tag = GeneralCategory
        });
        foreach (var provider in _registry.Providers)
        {
            CategoryList.Items.Add(new ListBoxItem
            {
                Content = provider.Title,
                Tag = provider
            });
        }

        Loaded += (_, _) => SelectInitial(initialModuleId);
    }

    private void SelectInitial(string? moduleId)
    {
        foreach (var item in CategoryList.Items)
        {
            if (item is not ListBoxItem { Tag: not null } category)
            {
                continue;
            }

            var isGeneral = category.Tag is string tag && tag == GeneralCategory;
            var isModule = category.Tag is IModuleSettingsProvider provider &&
                           string.Equals(provider.ModuleId, moduleId, StringComparison.OrdinalIgnoreCase);
            if (isGeneral && moduleId is null || isModule)
            {
                CategoryList.SelectedItem = category;
                return;
            }
        }

        if (CategoryList.Items.Count > 0)
        {
            CategoryList.SelectedIndex = 0;
        }
    }

    private void CategoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryList.SelectedItem is not ListBoxItem { Tag: not null } category)
        {
            return;
        }

        SettingsHost.Content = category.Tag switch
        {
            IModuleSettingsProvider provider => provider.CreateView(),
            _ => GeneralView()
        };
    }

    private FrameworkElement GeneralView()
    {
        if (_generalView is not null)
        {
            return _generalView;
        }

        var panel = new StackPanel();
        var card = new Border
        {
            Padding = new Thickness(18),
            Style = (Style)FindResource("SectionCard")
        };
        var content = new StackPanel();
        content.Children.Add(new TextBlock
        {
            Text = "GIAO DIỆN",
            Style = (Style)FindResource("FieldLabel")
        });
        content.Children.Add(new TextBlock
        {
            Text = "Chủ đề này áp dụng cho Dashboard và mọi tiện ích.",
            Margin = new Thickness(0, 0, 0, 10),
            FontSize = 12,
            Foreground = (System.Windows.Media.Brush)FindResource("TextMutedBrush"),
            TextWrapping = TextWrapping.Wrap
        });

        AddThemeOption(content, ThemePreference.Light, "Màu sáng", "Giao diện sáng, tương phản rõ.");
        AddThemeOption(content, ThemePreference.Dark, "Màu tối", "Giảm độ sáng nền trong môi trường thiếu sáng.");
        AddThemeOption(content, ThemePreference.System, "Theo Windows", "Tự dùng chế độ sáng hoặc tối theo cài đặt Windows.");

        card.Child = content;
        panel.Children.Add(card);
        _generalView = panel;
        return panel;
    }

    private void AddThemeOption(Panel parent, ThemePreference theme, string title, string description)
    {
        var option = new RadioButton
        {
            GroupName = "ThemePreference",
            Tag = theme,
            IsChecked = (_shellSettings.Theme ?? ThemePreference.Light) == theme,
            Style = (Style)FindResource("SettingsThemeOption"),
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(option, $"Giao diện {title}");
        var content = new StackPanel();
        content.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold
        });
        content.Children.Add(new TextBlock
        {
            Text = description,
            Margin = new Thickness(0, 3, 0, 0),
            FontSize = 12,
            Foreground = (System.Windows.Media.Brush)FindResource("TextMutedBrush")
        });
        option.Content = content;
        _themeOptions.Add(option);
        parent.Children.Add(option);
    }

    private async void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        if (CategoryList.SelectedItem is ListBoxItem { Tag: IModuleSettingsProvider provider })
        {
            try
            {
                await provider.SaveAsync();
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
                    $"Không lưu được cài đặt {provider.Title}. {exception.Message}",
                    "Lỗi lưu cài đặt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }

        if (CategoryList.SelectedItem is ListBoxItem { Tag: string category } &&
            category == GeneralCategory)
        {
            var theme = _themeOptions.FirstOrDefault(option => option.IsChecked == true)?.Tag
                        as ThemePreference? ?? ThemePreference.Light;
            _themeService.Apply(theme);
            _shellSettings.Theme = theme;
            try
            {
                await _settingsStore.SaveAsync(_shellSettings);
            }
            catch (Exception exception) when (
                exception is System.IO.IOException or
                    UnauthorizedAccessException or
                    ArgumentException)
            {
                MessageBox.Show(
                    this,
                    $"Không lưu được cài đặt Shell. {exception.Message}",
                    "Lỗi lưu cài đặt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }

        DialogResult = true;
    }
}
using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace BizNext.Shell;

public enum NavigationDisplayMode
{
    Expanded,
    Collapsed,
    Hidden
}

public enum NavigationLayoutMode
{
    LeftSidebar,
    TopBar,
    Hybrid
}

public partial class ShellNavigation : UserControl
{
    public static readonly DependencyProperty DisplayModeProperty = DependencyProperty.Register(
        nameof(DisplayMode),
        typeof(NavigationDisplayMode),
        typeof(ShellNavigation),
        new PropertyMetadata(NavigationDisplayMode.Expanded, OnDisplayModeChanged));

    public static readonly DependencyProperty LayoutModeProperty = DependencyProperty.Register(
        nameof(LayoutMode),
        typeof(NavigationLayoutMode),
        typeof(ShellNavigation),
        new PropertyMetadata(NavigationLayoutMode.LeftSidebar));

    public static readonly DependencyProperty IsOverlayProperty = DependencyProperty.Register(
        nameof(IsOverlay),
        typeof(bool),
        typeof(ShellNavigation),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IsAutoResponsiveProperty = DependencyProperty.Register(
        nameof(IsAutoResponsive),
        typeof(bool),
        typeof(ShellNavigation),
        new PropertyMetadata(true));

    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ShellNavigation),
        new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem),
        typeof(object),
        typeof(ShellNavigation),
        new PropertyMetadata(null));

    public static readonly DependencyProperty HeaderContentProperty = DependencyProperty.Register(
        nameof(HeaderContent),
        typeof(object),
        typeof(ShellNavigation),
        new PropertyMetadata(null));

    public static readonly DependencyProperty SidebarWidthProperty = DependencyProperty.Register(
        nameof(SidebarWidth),
        typeof(double),
        typeof(ShellNavigation),
        new PropertyMetadata(240d));

    public static readonly DependencyProperty ItemPaddingProperty = DependencyProperty.Register(
        nameof(ItemPadding),
        typeof(Thickness),
        typeof(ShellNavigation),
        new PropertyMetadata(new Thickness(14, 11, 14, 11)));

    public ShellNavigation()
    {
        InitializeComponent();
        UpdateLayoutForMode();
    }

    public NavigationDisplayMode DisplayMode
    {
        get => (NavigationDisplayMode)GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    public NavigationLayoutMode LayoutMode
    {
        get => (NavigationLayoutMode)GetValue(LayoutModeProperty);
        set => SetValue(LayoutModeProperty, value);
    }

    public bool IsOverlay
    {
        get => (bool)GetValue(IsOverlayProperty);
        set => SetValue(IsOverlayProperty, value);
    }

    public bool IsAutoResponsive
    {
        get => (bool)GetValue(IsAutoResponsiveProperty);
        set => SetValue(IsAutoResponsiveProperty, value);
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public object? HeaderContent
    {
        get => GetValue(HeaderContentProperty);
        set => SetValue(HeaderContentProperty, value);
    }

    public double SidebarWidth
    {
        get => (double)GetValue(SidebarWidthProperty);
        private set => SetValue(SidebarWidthProperty, value);
    }

    public Thickness ItemPadding
    {
        get => (Thickness)GetValue(ItemPaddingProperty);
        private set => SetValue(ItemPaddingProperty, value);
    }

    public RadioButton DashboardButton => (RadioButton)FindName("DashboardNavigation")!;

    public ListBox ModuleList => (ListBox)FindName("SidebarModuleList")!;

    public Button SettingsActionButton => (Button)FindName("SettingsButton")!;

    private static void OnDisplayModeChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        ((ShellNavigation)owner).UpdateLayoutForMode();
    }

    private void UpdateLayoutForMode()
    {
        var expanded = DisplayMode == NavigationDisplayMode.Expanded;
        SidebarWidth = DisplayMode switch
        {
            NavigationDisplayMode.Expanded => 240,
            NavigationDisplayMode.Collapsed => 64,
            _ => 0
        };
        Visibility = expanded || DisplayMode == NavigationDisplayMode.Collapsed
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (FindName("SidebarGrid") is Grid sidebarGrid)
        {
            sidebarGrid.Margin = expanded
                ? new Thickness(16, 20, 16, 20)
                : new Thickness(8, 12, 8, 12);
            if (sidebarGrid.RowDefinitions.Count > 1)
            {
                sidebarGrid.RowDefinitions[1].Height = expanded
                    ? new GridLength(24)
                    : new GridLength(8);
            }
        }

        ItemPadding = expanded
            ? new Thickness(14, 11, 14, 11)
            : new Thickness(8, 6, 8, 6);

        if (FindName("LogoText") is FrameworkElement logoText)
        {
            logoText.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        if (FindName("DashboardText") is FrameworkElement dashboardText)
        {
            dashboardText.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        if (FindName("UtilitiesLabel") is FrameworkElement utilitiesLabel)
        {
            utilitiesLabel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        if (FindName("SettingsText") is FrameworkElement settingsText)
        {
            settingsText.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
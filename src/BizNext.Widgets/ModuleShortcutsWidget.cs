using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using BizNext.Contracts.Navigation;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Utils;
using BizNext.Infrastructure.Modules;
using Material.Icons.WPF;

namespace BizNext.Widgets;

/// <summary>Lối tắt tới các module, dùng chung <see cref="ModuleNavigationService"/>.</summary>
internal sealed class ModuleShortcutsWidget : IWidget
{
    private readonly ModuleCatalog _catalog;
    private readonly ModuleNavigationService _navigation;
    private readonly StackPanel _view = new();

    public ModuleShortcutsWidget(
        WidgetInstance instance,
        WidgetDescriptor descriptor,
        ModuleCatalog catalog,
        ModuleNavigationService navigation)
    {
        Instance = instance;
        Descriptor = descriptor;
        _catalog = catalog;
        _navigation = navigation;
        View = _view;
        Rebuild();
    }

    public WidgetInstance Instance { get; }

    public WidgetDescriptor Descriptor { get; }

    public object View { get; }

    public Task ActivateAsync(CancellationToken cancellationToken = default)
    {
        Rebuild();
        return Task.CompletedTask;
    }

    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        Rebuild();
        return Task.CompletedTask;
    }

    public void Deactivate()
    {
    }

    public void Dispose()
    {
    }

    private void Rebuild()
    {
        _view.Children.Clear();
        var modules = Instance.Size.Columns <= 1
            ? _catalog.Modules.Take(2)
            : _catalog.Modules;
        foreach (var module in modules)
        {
            var button = new Button
            {
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new MaterialIcon
                        {
                            Kind = MaterialIconKindMapper.ToKind(module.Metadata.Icon),
                            Width = 16,
                            Height = 16,
                            VerticalAlignment = VerticalAlignment.Center
                        },
                        new TextBlock
                        {
                            Text = module.Metadata.Name,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(8, 0, 0, 0)
                        }
                    }
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            button.SetResourceReference(FrameworkElement.StyleProperty, "SecondaryButton");
            AutomationProperties.SetName(button, $"Mở {module.Metadata.Name}");
            var moduleId = module.Metadata.Id;
            button.Click += (_, _) => _navigation.Navigate(new NavigationRequest(moduleId));
            _view.Children.Add(button);
        }
    }
}
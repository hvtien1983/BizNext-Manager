using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Components;

namespace BizNext.Shell.Widgets;

/// <summary>Một ô Dashboard: WidgetCard + toolbar di chuyển/đổi cỡ/xóa.</summary>
internal sealed class WidgetTile : Grid
{
    private readonly WidgetCard _card;

    public WidgetTile(WidgetInstance instance, WidgetDescriptor descriptor)
    {
        Instance = instance;
        Descriptor = descriptor;
        ClipToBounds = true;

        _card = new WidgetCard
        {
            Header = descriptor.Title,
            Icon = BuiltInWidgets.IconFor(descriptor.Kind),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        _card.SetResourceReference(FrameworkElement.StyleProperty, "WidgetCard");

        var toolbar = BuildToolbar();
        Children.Add(_card);
        Children.Add(toolbar);
    }

    public WidgetInstance Instance { get; }

    public WidgetDescriptor Descriptor { get; }

    internal WidgetCardState State => _card.State;

    public event Action<WidgetInstance>? MoveUpRequested;

    public event Action<WidgetInstance>? MoveDownRequested;

    public event Action<WidgetInstance>? MoveLeftRequested;

    public event Action<WidgetInstance>? MoveRightRequested;

    public event Action<WidgetInstance>? ResizeRequested;

    public event Action<WidgetInstance>? RemoveRequested;

    public void SetContent(FrameworkElement? view) => _card.Content = view;

    public void SetState(WidgetCardState state, string? message = null)
    {
        _card.State = state;
        _card.Message = message ?? string.Empty;
    }

    public void SetRetry(ICommand? command) => _card.RetryCommand = command;

    private FrameworkElement BuildToolbar()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(8)
        };

        AddToolButton(panel, "↑", "Di chuyển lên", () => MoveUpRequested?.Invoke(Instance));
        AddToolButton(panel, "↓", "Di chuyển xuống", () => MoveDownRequested?.Invoke(Instance));
        AddToolButton(panel, "←", "Di chuyển sang trái", () => MoveLeftRequested?.Invoke(Instance));
        AddToolButton(panel, "→", "Di chuyển sang phải", () => MoveRightRequested?.Invoke(Instance));
        AddToolButton(panel, "⤢", "Đổi kích thước", () => ResizeRequested?.Invoke(Instance));
        AddToolButton(panel, "✕", "Xóa widget", () => RemoveRequested?.Invoke(Instance));

        return new Border
        {
            Background = (Brush?)Application.Current?.TryFindResource("SurfaceHeaderBrush") ??
                         Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(4, 2, 4, 2),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(8),
            Child = panel
        };
    }

    private static void AddToolButton(Panel panel, string glyph, string name, Action click)
    {
        var button = new Button
        {
            Content = glyph,
            Padding = new Thickness(5, 2, 5, 2),
            Margin = new Thickness(0, 0, 2, 0),
            FontSize = 11,
            Cursor = System.Windows.Input.Cursors.Hand,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => click();
        panel.Children.Add(button);
    }
}
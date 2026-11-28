using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Components;

namespace BizNext.Shell.Widgets;

/// <summary>Một ô Dashboard: WidgetCard + toolbar đổi cỡ/xóa; kéo thả bằng tiêu đề.</summary>
internal sealed class WidgetTile : Grid
{
    private readonly WidgetCard _card;
    private Point _dragStart;
    private bool _dragging;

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

        Children.Add(_card);
        Children.Add(BuildToolbar());

        PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
    }

    public WidgetInstance Instance { get; }

    public WidgetDescriptor Descriptor { get; }

    internal WidgetCardState State => _card.State;

    public event Action<WidgetInstance, Point>? DragStarted;

    public event Action<WidgetInstance, Point>? DragMoved;

    public event Action<WidgetInstance, Point>? DragEnded;

    public event Action<WidgetInstance>? ResizeRequested;

    public event Action<WidgetInstance>? RemoveRequested;

    public void SetContent(FrameworkElement? view) => _card.Content = view;

    public void SetState(WidgetCardState state, string? message = null)
    {
        _card.State = state;
        _card.Message = message ?? string.Empty;
    }

    public void SetRetry(ICommand? command) => _card.RetryCommand = command;

    private void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsOverButton(e.OriginalSource))
        {
            return;
        }

        _dragStart = e.GetPosition(this);
        _dragging = true;
        Cursor = Cursors.SizeAll;
        Opacity = 0.75;
        CaptureMouse();
        DragStarted?.Invoke(Instance, _dragStart);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        DragMoved?.Invoke(Instance, e.GetPosition(this));
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        var position = e.GetPosition(this);
        _dragging = false;
        Cursor = Cursors.Arrow;
        Opacity = 1;
        ReleaseMouseCapture();
        DragEnded?.Invoke(Instance, position);
    }

    private static bool IsOverButton(object? source)
    {
        var current = source as DependencyObject;
        while (current is not null)
        {
            if (current is Button)
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private FrameworkElement BuildToolbar()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(8)
        };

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
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => click();
        panel.Children.Add(button);
    }
}
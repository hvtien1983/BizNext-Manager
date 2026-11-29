using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BizNext.Contracts.Widgets;
using BizNext.DesignSystem.Components;
using Material.Icons;
using Material.Icons.WPF;

namespace BizNext.Widgets;

/// <summary>Một ô Dashboard: WidgetCard + toolbar Min/Max/xóa; kéo thả bằng tiêu đề.</summary>
internal sealed class WidgetTile : Grid
{
    private readonly WidgetCard _card;
    private FrameworkElement? _headerElement;
    private MaterialIcon? _resizeIcon;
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
        _card.ApplyTemplate();
        _headerElement = _card.Template?.FindName("HeaderPanel", _card) as FrameworkElement;

        Children.Add(_card);
        AddToolbarButtons();

        PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
    }

    public WidgetInstance Instance { get; private set; }

    public WidgetDescriptor Descriptor { get; }

    internal WidgetCardState State => _card.State;

    internal void UpdateInstance(WidgetInstance instance)
    {
        Instance = instance;
        UpdateResizeIcon();
    }

    public event Action<WidgetInstance, Point>? DragStarted;

    public event Action<WidgetInstance, Point>? DragMoved;

    public event Action<WidgetInstance, Point>? DragEnded;

    public event Action<WidgetInstance, WidgetSize>? ResizeRequested;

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
        if (!IsOverHeader(e.OriginalSource) || IsOverButton(e.OriginalSource))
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

    private bool IsOverHeader(object? source)
    {
        if (_headerElement is null)
        {
            return false;
        }

        var current = source as DependencyObject;
        while (current is not null)
        {
            if (ReferenceEquals(current, _headerElement))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private void AddToolbarButtons()
    {
        var remove = BuildToolButton(
            MaterialIconKind.Close,
            "Xóa widget",
            () => RemoveRequested?.Invoke(Instance));
        remove.HorizontalAlignment = HorizontalAlignment.Right;
        remove.VerticalAlignment = VerticalAlignment.Top;
        remove.Margin = new Thickness(0, 4, 4, 0);
        Children.Add(remove);

        if (Descriptor.Resizable && Descriptor.MinSize != Descriptor.MaxSize)
        {
            var resize = BuildToolButton(
                MaterialIconKind.ArrowExpandAll,
                "Min/Max",
                ToggleMinMax);
            resize.HorizontalAlignment = HorizontalAlignment.Right;
            resize.VerticalAlignment = VerticalAlignment.Bottom;
            resize.Margin = new Thickness(0, 0, 4, 4);
            _resizeIcon = (MaterialIcon)resize.Content;
            UpdateResizeIcon();
            Children.Add(resize);
        }
    }

    private void UpdateResizeIcon()
    {
        if (_resizeIcon is null)
        {
            return;
        }

        _resizeIcon.Kind = Instance.Size == Descriptor.MinSize
            ? MaterialIconKind.ArrowExpandAll
            : MaterialIconKind.ArrowCollapseAll;
    }

    private void ToggleMinMax()
    {
        var target = Instance.Size == Descriptor.MinSize
            ? Descriptor.MaxSize
            : Descriptor.MinSize;
        ResizeRequested?.Invoke(Instance, target);
    }

    private static Button BuildToolButton(MaterialIconKind kind, string name, Action click)
    {
        var button = new Button
        {
            Content = new MaterialIcon
            {
                Kind = kind,
                Width = 14,
                Height = 14
            },
            Padding = new Thickness(2),
            Margin = new Thickness(0),
            Cursor = Cursors.Hand,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => click();
        return button;
    }
}
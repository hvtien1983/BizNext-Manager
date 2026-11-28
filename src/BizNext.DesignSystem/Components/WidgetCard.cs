using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BizNext.Contracts.Widgets;

namespace BizNext.DesignSystem.Components;

/// <summary>
/// Thẻ widget với các trạng thái Loading/Content/Error/Locked. Style mặc định
/// theo key <c>WidgetCard</c> trong DesignSystem.
/// </summary>
public sealed class WidgetCard : ContentControl
{
    public static readonly DependencyProperty StateProperty =
        DependencyProperty.Register(nameof(State), typeof(WidgetCardState),
            typeof(WidgetCard), new PropertyMetadata(WidgetCardState.Content));

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(object),
            typeof(WidgetCard), new PropertyMetadata(null));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(object),
            typeof(WidgetCard), new PropertyMetadata(null));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string),
            typeof(WidgetCard), new PropertyMetadata(string.Empty));

    public WidgetCardState State
    {
        get => (WidgetCardState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    public static readonly DependencyProperty RetryCommandProperty =
        DependencyProperty.Register(nameof(RetryCommand), typeof(ICommand),
            typeof(WidgetCard), new PropertyMetadata(null));
}
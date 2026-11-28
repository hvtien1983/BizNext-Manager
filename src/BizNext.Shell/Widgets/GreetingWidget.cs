using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Widgets;

namespace BizNext.Shell.Widgets;

/// <summary>Thẻ chào theo giờ và ngày hiện tại; không dùng timer.</summary>
internal sealed class GreetingWidget : IWidget
{
    private readonly TimeProvider _timeProvider;
    private readonly TextBlock _view = new();

    public GreetingWidget(WidgetInstance instance, WidgetDescriptor descriptor, TimeProvider timeProvider)
    {
        Instance = instance;
        Descriptor = descriptor;
        _timeProvider = timeProvider;

        _view.TextWrapping = TextWrapping.Wrap;
        _view.FontSize = 14;
        _view.VerticalAlignment = VerticalAlignment.Center;
        _view.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        View = _view;
    }

    public WidgetInstance Instance { get; }

    public WidgetDescriptor Descriptor { get; }

    public FrameworkElement View { get; }

    public Task ActivateAsync(CancellationToken cancellationToken = default)
    {
        Render();
        return Task.CompletedTask;
    }

    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        Render();
        return Task.CompletedTask;
    }

    public void Deactivate()
    {
    }

    public void Dispose()
    {
    }

    private void Render()
    {
        var now = _timeProvider.GetUtcNow().ToLocalTime();
        var greeting = now.Hour switch
        {
            < 12 => "Chào buổi sáng",
            < 18 => "Chào buổi chiều",
            _ => "Chào buổi tối"
        };
        _view.Text = $"{greeting}\n{now:dddd, dd/MM/yyyy}";
    }
}
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BizNext.Contracts.Widgets;

namespace BizNext.Shell.Widgets;

/// <summary>Đồng hồ dùng <see cref="TimeProvider"/> để test được; timer dừng khi ẩn.</summary>
internal sealed class ClockWidget : IWidget
{
    private readonly TimeProvider _timeProvider;
    private readonly TextBlock _view = new();
    private DispatcherTimer? _timer;

    public ClockWidget(WidgetInstance instance, WidgetDescriptor descriptor, TimeProvider timeProvider)
    {
        Instance = instance;
        Descriptor = descriptor;
        _timeProvider = timeProvider;

        _view.HorizontalAlignment = HorizontalAlignment.Center;
        _view.VerticalAlignment = VerticalAlignment.Center;
        _view.FontSize = instance.Size is WidgetSize.Small ? 20 : 32;
        _view.FontWeight = FontWeights.Bold;
        _view.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        View = _view;
    }

    public WidgetInstance Instance { get; }

    public WidgetDescriptor Descriptor { get; }

    public FrameworkElement View { get; }

    internal bool IsTimerRunning => _timer is { IsEnabled: true };

    public Task ActivateAsync(CancellationToken cancellationToken = default)
    {
        Render();
        StartTimer();
        return Task.CompletedTask;
    }

    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        Render();
        return Task.CompletedTask;
    }

    public void Deactivate() => StopTimer();

    public void Dispose() => StopTimer();

    private void StartTimer()
    {
        StopTimer();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Render();
        _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer is null)
        {
            return;
        }

        _timer.Stop();
        _timer = null;
    }

    private void Render()
    {
        var now = _timeProvider.GetUtcNow().ToLocalTime();
        _view.Text = now.ToString("HH:mm:ss");
        _view.ToolTip = now.ToString("dddd, dd/MM/yyyy");
    }
}
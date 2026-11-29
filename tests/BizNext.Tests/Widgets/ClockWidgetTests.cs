using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Widgets;
using BizNext.Widgets;

namespace BizNext.Tests.Widgets;

public sealed class ClockWidgetTests
{
    private static WidgetDescriptor Descriptor() =>
        new("widget.clock", "Đồng hồ", "clock", string.Empty,
            WidgetSize.Wide,
            [WidgetSize.Small, WidgetSize.Wide, WidgetSize.Large],
            WidgetOwnerKind.Standalone);

    private static WidgetInstance Instance() =>
        new("i-1", "widget.clock", 0, 0, WidgetSize.Wide, new Dictionary<string, string>());

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                error = exception;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            throw new InvalidOperationException("ClockWidget test failed.", error);
        }
    }

    [Fact]
    public void ActivateRendersTimeAndStartsTimerThenDeactivateStops()
    {
        RunSta(() =>
        {
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 28, 10, 20, 30, TimeSpan.FromHours(7)));
            var widget = new ClockWidget(Instance(), Descriptor(), time);

            widget.ActivateAsync().GetAwaiter().GetResult();

            Assert.True(widget.IsTimerRunning);
            Assert.Equal(time.Local.ToLocalTime().ToString("HH:mm:ss"), ((TextBlock)widget.View).Text);

            widget.Deactivate();
            Assert.False(widget.IsTimerRunning);
        });
    }

    [Fact]
    public void RefreshUsesCurrentTime()
    {
        RunSta(() =>
        {
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 11, 28, 10, 20, 30, TimeSpan.FromHours(7)));
            var widget = new ClockWidget(Instance(), Descriptor(), time);
            widget.ActivateAsync().GetAwaiter().GetResult();

            time.Local = new DateTimeOffset(2026, 11, 28, 23, 5, 0, TimeSpan.FromHours(7));
            widget.RefreshAsync().GetAwaiter().GetResult();

            Assert.Equal(time.Local.ToLocalTime().ToString("HH:mm:ss"), ((TextBlock)widget.View).Text);
            widget.Dispose();
            Assert.False(widget.IsTimerRunning);
        });
    }

    private sealed class FakeTimeProvider(DateTimeOffset local) : TimeProvider
    {
        public DateTimeOffset Local { get; set; } = local;

        public override DateTimeOffset GetUtcNow() => Local;
    }
}
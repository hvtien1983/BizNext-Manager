using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;

namespace BizNext.Modules.WeatherCalendar;

public sealed class WeatherCalendarModule(TimeProvider timeProvider) : IBizNextModule
{
    public BizNextModuleMetadata Metadata { get; } = new(
        "biznext.module.weathercalendar",
        "Lịch & Thời tiết",
        "Theo dõi lịch trình và thông tin thời tiết.",
        "Tiện ích")
    {
        Icon = "CalendarMonth",
        Order = 3
    };

    public FrameworkElement CreateView() => new WeatherCalendarModuleView(timeProvider);

    public IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; } = [];

    public IWidgetProvider? CreateWidgetProvider(string widgetId) => null;
}

internal sealed class WeatherCalendarModuleView : UserControl
{
    private readonly TextBlock _clock;
    private readonly TimeProvider _timeProvider;

    public WeatherCalendarModuleView(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        SetResourceReference(BackgroundProperty, "SurfaceCanvasBrush");

        var title = new TextBlock
        {
            Text = "Lịch & Thời tiết",
            FontSize = 24,
            FontWeight = FontWeights.Bold
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");

        _clock = new TextBlock
        {
            Margin = new Thickness(0, 12, 0, 0),
            FontSize = 18
        };
        _clock.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");

        var refresh = new Button
        {
            Content = "Cập nhật",
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
            Padding = new Thickness(14, 7, 14, 7)
        };
        refresh.Click += (_, _) => Render();

        var card = new Border
        {
            Margin = new Thickness(24),
            Padding = new Thickness(28),
            Child = new StackPanel
            {
                Children = { title, _clock, refresh }
            }
        };
        card.SetResourceReference(StyleProperty, "SectionCard");
        Content = card;
        Render();
    }

    private void Render()
    {
        var now = _timeProvider.GetUtcNow().ToLocalTime();
        _clock.Text = now.ToString("dddd, dd/MM/yyyy HH:mm");
    }
}

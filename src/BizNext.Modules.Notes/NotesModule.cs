using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;

namespace BizNext.Modules.Notes;

public sealed class NotesModule : IBizNextModule
{
    public BizNextModuleMetadata Metadata { get; } = new(
        "biznext.module.notes",
        "Ghi chú",
        "Ghi lại ý tưởng và công việc cần nhớ.",
        "Năng suất")
    {
        Icon = "NoteText",
        Order = 2
    };

    public FrameworkElement CreateView() => new NotesModuleView();

    public IReadOnlyList<WidgetDescriptor> WidgetDescriptors { get; } =
    [
        new WidgetDescriptor(
            "widget.notes.note",
            "Ghi chú",
            "note",
            "biznext.module.notes",
            new WidgetSize(2, 3),
            [new WidgetSize(2, 3), new WidgetSize(4, 5)],
            WidgetOwnerKind.Module,
            new WidgetSize(2, 3),
            new WidgetSize(4, 5))
    ];

    public IWidgetProvider? CreateWidgetProvider(string widgetId) =>
        string.Equals(widgetId, "widget.notes.note", StringComparison.OrdinalIgnoreCase)
            ? new NotesWidgetProvider()
            : null;
}

internal sealed class NotesWidgetProvider : IWidgetProvider
{
    public string WidgetId => "widget.notes.note";

    public IWidget Create(WidgetInstance instance) => new NoteWidget(instance);
}

internal sealed class NoteWidget : IWidget
{
    private readonly TextBlock _note;

    public NoteWidget(WidgetInstance instance)
    {
        Instance = instance;
        Descriptor = new WidgetDescriptor(
            "widget.notes.note",
            "Ghi chú",
            "note",
            "biznext.module.notes",
            new WidgetSize(2, 3),
            [new WidgetSize(2, 3), new WidgetSize(4, 5)],
            WidgetOwnerKind.Module,
            new WidgetSize(2, 3),
            new WidgetSize(4, 5));

        var noteId = instance.Settings.TryGetValue("noteId", out var value)
            ? value
            : "Chưa chọn ghi chú";
        _note = new TextBlock
        {
            Text = noteId,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 14
        };
        _note.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");

        View = new Border
        {
            Padding = new Thickness(12),
            Child = _note
        };
    }

    public WidgetInstance Instance { get; }

    public WidgetDescriptor Descriptor { get; }

    public object View { get; }

    public Task ActivateAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void Deactivate()
    {
    }

    public void Dispose()
    {
    }
}

internal sealed class NotesModuleView : UserControl
{
    public NotesModuleView()
    {
        SetResourceReference(BackgroundProperty, "SurfaceCanvasBrush");

        var title = new TextBlock
        {
            Text = "Ghi chú",
            FontSize = 24,
            FontWeight = FontWeights.Bold
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");

        var description = new TextBlock
        {
            Text = "Tiện ích ghi chú sẽ được bổ sung trong giai đoạn tiếp theo.",
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap
        };
        description.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");

        var card = new Border
        {
            Margin = new Thickness(24),
            Padding = new Thickness(28),
            Child = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    title,
                    description
                }
            }
        };
        card.SetResourceReference(StyleProperty, "SectionCard");
        Content = card;
    }
}

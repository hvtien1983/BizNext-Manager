using System.IO;
using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;

namespace BizNext.Modules.Notes;

public sealed class NotesModule(IAppPaths appPaths) : IBizNextModule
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

    public FrameworkElement CreateView() => new NotesModuleView(appPaths);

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
    private readonly string _notesPath;
    private readonly TextBox _text;

    public NotesModuleView(IAppPaths appPaths)
    {
        ArgumentNullException.ThrowIfNull(appPaths);
        SetResourceReference(BackgroundProperty, "SurfaceCanvasBrush");
        _notesPath = Path.Combine(
            appPaths.LocalAppDataDirectory,
            "BizNext-Manager",
            "notes.txt");

        var title = new TextBlock
        {
            Text = "Ghi chú",
            FontSize = 24,
            FontWeight = FontWeights.Bold
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");

        _text = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(12),
            Margin = new Thickness(0, 16, 0, 12),
            MinHeight = 260
        };
        _text.Text = File.Exists(_notesPath) ? File.ReadAllText(_notesPath) : string.Empty;

        var save = new Button
        {
            Content = "Lưu ghi chú",
            HorizontalAlignment = HorizontalAlignment.Right,
            Padding = new Thickness(14, 7, 14, 7)
        };
        save.Click += (_, _) => Save();

        var status = new TextBlock
        {
            Margin = new Thickness(0, 10, 0, 0),
            FontSize = 12
        };
        status.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
        save.Click += (_, _) => status.Text = "Đã lưu ghi chú.";

        var card = new Border
        {
            Margin = new Thickness(24),
            Padding = new Thickness(28),
            Child = new StackPanel
            {
                Children = { title, _text, save, status }
            }
        };
        card.SetResourceReference(StyleProperty, "SectionCard");
        Content = card;
    }

    private void Save()
    {
        var directory = Path.GetDirectoryName(_notesPath)!;
        Directory.CreateDirectory(directory);
        File.WriteAllText(_notesPath, _text.Text);
    }
}

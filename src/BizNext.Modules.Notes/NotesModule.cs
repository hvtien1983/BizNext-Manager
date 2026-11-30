using BizNext.Contracts;
using BizNext.Contracts.Models;
using BizNext.Contracts.Widgets;
using BizNext.Modules.Notes.Core;
using BizNext.Modules.Notes.ViewModels;
using BizNext.Modules.Notes.Views;
using System.Windows;
using System.Windows.Controls;

namespace BizNext.Modules.Notes;

public sealed class NotesModule(INotesService notesService) : IBizNextModule, IBizNextModuleLifecycle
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

    private readonly NotesViewModel _viewModel = new(notesService);
    private NotesView? _view;

    public object CreateView()
    {
        _view ??= new NotesView { DataContext = _viewModel };
        return _view;
    }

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

    public void Activate() => _ = _viewModel.InitializeAsync();

    public void Deactivate() => _viewModel.FlushPendingSave();

    public void Dispose() => _viewModel.Dispose();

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
}

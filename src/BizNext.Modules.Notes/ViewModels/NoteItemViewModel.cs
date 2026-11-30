using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BizNext.Modules.Notes.ViewModels;

public sealed partial class NoteItemViewModel : ObservableObject
{
    public Guid Id { get; }
    public Guid? NotebookId { get; }

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _body = string.Empty;

    [ObservableProperty]
    private string[] _tags = Array.Empty<string>();

    [ObservableProperty]
    private bool _isPinned;

    [ObservableProperty]
    private DateTimeOffset _updatedAtUtc;

    [ObservableProperty]
    private bool _inTrash;

    public NoteItemViewModel(Core.Note note)
    {
        Id = note.Id;
        NotebookId = note.NotebookId;
        UpdateFrom(note);
    }

    public void UpdateFrom(Core.Note note)
    {
        Title = note.Title;
        Body = note.Body;
        Tags = note.Tags;
        IsPinned = note.IsPinned;
        UpdatedAtUtc = note.UpdatedAtUtc;
        InTrash = note.InTrash;
    }
}

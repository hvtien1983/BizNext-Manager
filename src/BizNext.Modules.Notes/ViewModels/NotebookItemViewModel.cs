using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BizNext.Modules.Notes.ViewModels;

public enum NotebookSpecialType
{
    None,
    All,
    Pinned,
    Trash
}

public sealed partial class NotebookItemViewModel : ObservableObject
{
    public Guid Id { get; }

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private NotebookSpecialType _specialType;

    [ObservableProperty]
    private int _noteCount;

    public NotebookItemViewModel(Core.Notebook notebook)
    {
        Id = notebook.Id;
        Name = notebook.Name;
        SpecialType = NotebookSpecialType.None;
    }

    public NotebookItemViewModel(Guid id, string name, NotebookSpecialType specialType, int noteCount = 0)
    {
        Id = id;
        Name = name;
        SpecialType = specialType;
        NoteCount = noteCount;
    }

    public string IconName => SpecialType switch
    {
        NotebookSpecialType.All => "FolderOutline",
        NotebookSpecialType.Pinned => "PinOutline",
        NotebookSpecialType.Trash => "DeleteOutline",
        _ => "FolderOutline"
    };

    public string DisplayName => NoteCount > 0 ? $"{Name}  ({NoteCount})" : Name;
}

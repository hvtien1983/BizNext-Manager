using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BizNext.Modules.Notes.ViewModels;

public sealed partial class NotebookItemViewModel : ObservableObject
{
    public Guid Id { get; }

    [ObservableProperty]
    private string _name = string.Empty;

    public NotebookItemViewModel(Core.Notebook notebook)
    {
        Id = notebook.Id;
        Name = notebook.Name;
    }
}

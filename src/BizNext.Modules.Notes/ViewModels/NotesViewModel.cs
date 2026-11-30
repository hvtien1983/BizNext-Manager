using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using BizNext.Modules.Notes.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BizNext.Modules.Notes.ViewModels;

public sealed partial class NotesViewModel : ObservableObject, IDisposable
{
    private readonly INotesService _service;
    private readonly Timer _autoSaveTimer;
    private bool _isLoading;
    private bool _disposed;
    private NoteItemViewModel? _pendingSave;

    [ObservableProperty]
    private ObservableCollection<NoteItemViewModel> _notes = new();

    [ObservableProperty]
    private ObservableCollection<NotebookItemViewModel> _notebooks = new();

    [ObservableProperty]
    private ObservableCollection<string> _tags = new();

    [ObservableProperty]
    private Guid? _selectedNotebookId;

    [ObservableProperty]
    private string _selectedTag = string.Empty;

    [ObservableProperty]
    private string _searchKeyword = string.Empty;

    [ObservableProperty]
    private NoteItemViewModel? _selectedNote;

    [ObservableProperty]
    private string _editTitle = string.Empty;

    [ObservableProperty]
    private string _editBody = string.Empty;

    [ObservableProperty]
    private string _editTags = string.Empty;

    [ObservableProperty]
    private bool _isPinnedEdit;

    [ObservableProperty]
    private bool _isTrashMode;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public NotesViewModel(INotesService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _autoSaveTimer = new Timer(_ => _ = SavePendingAsync(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_isLoading) return;
        _isLoading = true;
        try
        {
            IsBusy = true;
            var notebooks = await _service.ListNotebooks(ct);
            Notebooks.Clear();
            foreach (var nb in notebooks) Notebooks.Add(new NotebookItemViewModel(nb));

            var tagList = await _service.ListTags(ct);
            Tags.Clear();
            foreach (var t in tagList) Tags.Add(t);

            _service.NotesChanged += OnNotesChanged;
            await RefreshNotesAsync(ct);
        }
        finally
        {
            _isLoading = false;
            IsBusy = false;
        }
    }

    private void OnNotesChanged(NotesChangeKind kind, Guid id)
    {
        _ = RefreshNotesAsync(CancellationToken.None);
    }

    public async Task RefreshNotesAsync(CancellationToken ct = default)
    {
        if (_isLoading) return;
        var selectedId = SelectedNote?.Id;
        var list = await _service.ListNotes(
            SelectedNotebookId,
            string.IsNullOrWhiteSpace(SelectedTag) ? null : SelectedTag,
            string.IsNullOrWhiteSpace(SearchKeyword) ? null : SearchKeyword,
            IsTrashMode,
            ct);

        var byId = Notes.ToDictionary(n => n.Id);
        Notes.Clear();
        foreach (var note in list)
        {
            if (byId.TryGetValue(note.Id, out var existing))
            {
                existing.UpdateFrom(note);
                Notes.Add(existing);
            }
            else
            {
                Notes.Add(new NoteItemViewModel(note));
            }
        }

        SelectedNote = selectedId is Guid sid
            ? Notes.FirstOrDefault(n => n.Id == sid)
            : (Notes.Count > 0 ? Notes[0] : null);
        UpdateStatus();
    }

    partial void OnSelectedNoteChanged(NoteItemViewModel? value)
    {
        _ = FlushPendingSaveAsync();
        if (value is null)
        {
            ClearEditor();
        }
        else
        {
            EditTitle = value.Title;
            EditBody = value.Body;
            EditTags = string.Join(", ", value.Tags);
            IsPinnedEdit = value.IsPinned;
        }
    }

    partial void OnEditTitleChanged(string value) => ScheduleAutoSave();
    partial void OnEditBodyChanged(string value) => ScheduleAutoSave();
    partial void OnEditTagsChanged(string value) => ScheduleAutoSave();
    partial void OnIsPinnedEditChanged(bool value) => ScheduleAutoSave();

    private void ScheduleAutoSave()
    {
        if (_isLoading || SelectedNote is null || _disposed) return;
        _pendingSave = SelectedNote;
        _autoSaveTimer.Change(800, Timeout.Infinite);
    }

    private async Task SavePendingAsync()
    {
        if (_disposed) return;
        var target = _pendingSave;
        _pendingSave = null;
        if (target is not null) await SaveNoteAsync(target);
    }

    [RelayCommand]
    private async Task SaveNote()
    {
        await FlushPendingSaveAsync();
        if (SelectedNote is not null) await SaveNoteAsync(SelectedNote);
    }

    private async Task SaveNoteAsync(NoteItemViewModel note)
    {
        var tags = ParseTags(EditTags);
        if (note.Title == EditTitle && note.Body == EditBody && TagsEqual(note.Tags, tags) && note.IsPinned == IsPinnedEdit)
            return;
        await _service.UpdateNote(note.Id, title: EditTitle, body: EditBody, tags: tags, isPinned: IsPinnedEdit);
        note.Title = EditTitle;
        note.Body = EditBody;
        note.Tags = tags;
        note.IsPinned = IsPinnedEdit;
        note.UpdatedAtUtc = DateTimeOffset.UtcNow;
        UpdateStatus();
    }

    [RelayCommand]
    private async Task NewNote()
    {
        await FlushPendingSaveAsync();
        var note = await _service.CreateNote(SelectedNotebookId, string.Empty, string.Empty);
        await RefreshNotesAsync();
        SelectedNote = Notes.FirstOrDefault(n => n.Id == note.Id);
    }

    [RelayCommand]
    private async Task TogglePin()
    {
        if (SelectedNote is null) return;
        await _service.SetPinned(SelectedNote.Id, !SelectedNote.IsPinned);
        SelectedNote.IsPinned = !SelectedNote.IsPinned;
    }

    [RelayCommand]
    private async Task MoveToTrash()
    {
        if (SelectedNote is null) return;
        await _service.MoveToTrash(SelectedNote.Id);
        SelectedNote = null;
    }

    [RelayCommand]
    private async Task RestoreNote()
    {
        if (SelectedNote is null) return;
        await _service.Restore(SelectedNote.Id);
    }

    [RelayCommand]
    private async Task DeletePermanently(Guid id)
    {
        await _service.DeletePermanently(id);
        if (SelectedNote?.Id == id) SelectedNote = null;
    }

    [RelayCommand]
    private async Task EmptyTrash()
    {
        await _service.EmptyTrash();
        SelectedNote = null;
    }

    [RelayCommand]
    private async Task ChangeNotebook()
    {
        await FlushPendingSaveAsync();
        await RefreshNotesAsync();
    }

    [RelayCommand]
    private async Task ChangeTagFilter()
    {
        await FlushPendingSaveAsync();
        await RefreshNotesAsync();
    }

    [RelayCommand]
    private async Task Search()
    {
        await FlushPendingSaveAsync();
        await RefreshNotesAsync();
    }

    [RelayCommand]
    private async Task ToggleTrash()
    {
        await FlushPendingSaveAsync();
        IsTrashMode = !IsTrashMode;
        await RefreshNotesAsync();
    }

    [RelayCommand]
    private async Task CreateNotebook(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        await _service.CreateNotebook(name.Trim());
        var notebooks = await _service.ListNotebooks();
        Notebooks.Clear();
        foreach (var nb in notebooks) Notebooks.Add(new NotebookItemViewModel(nb));
    }

    public void FlushPendingSave()
    {
        _autoSaveTimer.Change(Timeout.Infinite, Timeout.Infinite);
        var target = _pendingSave;
        _pendingSave = null;
        if (target is not null)
        {
            _ = SaveNoteAsync(target);
        }
    }

    private void ClearEditor()
    {
        EditTitle = string.Empty;
        EditBody = string.Empty;
        EditTags = string.Empty;
        IsPinnedEdit = false;
    }

    private static string[] ParseTags(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return Array.Empty<string>();
        return input.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool TagsEqual(string[] a, string[] b)
    {
        if (a.Length != b.Length) return false;
        return a.SequenceEqual(b, StringComparer.OrdinalIgnoreCase);
    }

    private void UpdateStatus()
    {
        var count = Notes.Count;
        StatusMessage = IsTrashMode
            ? $"{count} mục trong thùng rác"
            : count == 0 ? "Không có ghi chú" : $"{count} ghi chú";
    }

    private async Task FlushPendingSaveAsync()
    {
        _autoSaveTimer.Change(Timeout.Infinite, Timeout.Infinite);
        var target = _pendingSave;
        _pendingSave = null;
        if (target is not null) await SaveNoteAsync(target);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _autoSaveTimer.Change(Timeout.Infinite, Timeout.Infinite);
        _autoSaveTimer.Dispose();
        _service.NotesChanged -= OnNotesChanged;
    }
}

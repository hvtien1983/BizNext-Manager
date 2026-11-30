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
    private static readonly Guid AllNotebookId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid PinnedNotebookId = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid TrashNotebookId = Guid.Parse("00000000-0000-0000-0000-000000000003");

    private readonly INotesService _service;
    private readonly Timer _autoSaveTimer;
    private bool _disposed;
    private NoteItemViewModel? _pendingSave;

    [ObservableProperty]
    private ObservableCollection<NoteItemViewModel> _notes = new();

    [ObservableProperty]
    private ObservableCollection<NotebookItemViewModel> _notebooks = new();

    [ObservableProperty]
    private ObservableCollection<string> _tags = new();

    [ObservableProperty]
    private ObservableCollection<string> _sortOptions = new()
    {
        "Cập nhật gần nhất",
        "Tên (A-Z)",
        "Tên (Z-A)",
        "Tạo mới nhất"
    };

    [ObservableProperty]
    private Guid? _selectedNotebookId;

    [ObservableProperty]
    private string _selectedTag = string.Empty;

    [ObservableProperty]
    private string _selectedSort = "Cập nhật gần nhất";

    [ObservableProperty]
    private string _searchKeyword = string.Empty;

    [ObservableProperty]
    private string _notebookSearchKeyword = string.Empty;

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
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public NotesViewModel(INotesService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _autoSaveTimer = new Timer(_ => _ = SavePendingAsync(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (IsLoading) return;
        IsLoading = true;
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var notebooks = await _service.ListNotebooks(ct);
            Notebooks.Clear();
            Notebooks.Add(new NotebookItemViewModel(AllNotebookId, "Tất cả ghi chú", NotebookSpecialType.All));
            Notebooks.Add(new NotebookItemViewModel(PinnedNotebookId, "Đã ghim", NotebookSpecialType.Pinned));
            foreach (var nb in notebooks)
                Notebooks.Add(new NotebookItemViewModel(nb.Id, nb.Name, NotebookSpecialType.None));
            Notebooks.Add(new NotebookItemViewModel(TrashNotebookId, "Thùng rác", NotebookSpecialType.Trash));

            var tagList = await _service.ListTags(ct);
            Tags.Clear();
            foreach (var t in tagList) Tags.Add(t);

            _service.NotesChanged += OnNotesChanged;
            SelectedNotebookId = AllNotebookId;
            await RefreshNotesAsync(ct);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
            IsBusy = false;
        }
    }

    private void OnNotesChanged(NotesChangeKind kind, Guid id)
    {
        _ = RefreshNotesAsync(CancellationToken.None);
    }

    public async Task RefreshNotesAsync(CancellationToken ct = default)
    {
        if (IsLoading) return;
        var selectedId = SelectedNote?.Id;
        var includeTrash = SelectedNotebookId == TrashNotebookId;
        var notebookId = SelectedNotebookId is Guid id && id != AllNotebookId && id != PinnedNotebookId && id != TrashNotebookId
            ? id
            : (Guid?)null;

        var list = await _service.ListNotes(
            notebookId,
            string.IsNullOrWhiteSpace(SelectedTag) ? null : SelectedTag,
            string.IsNullOrWhiteSpace(SearchKeyword) ? null : SearchKeyword,
            includeTrash,
            ct);

        var filtered = list.Where(n =>
        {
            if (SelectedNotebookId == PinnedNotebookId) return n.IsPinned && !n.InTrash;
            return true;
        });

        var sorted = SortNotes(filtered);

        var byId = Notes.ToDictionary(n => n.Id);
        Notes.Clear();
        foreach (var note in sorted)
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

    private static IEnumerable<Core.Note> SortNotes(IEnumerable<Core.Note> notes)
    {
        return notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAtUtc);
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

    partial void OnSelectedNotebookIdChanged(Guid? value)
    {
        _ = RefreshNotesAsync();
        OnPropertyChanged(nameof(IsTrashView));
        OnPropertyChanged(nameof(IsInPinnedView));
    }

    partial void OnSelectedTagChanged(string value) => _ = RefreshNotesAsync();
    partial void OnSelectedSortChanged(string value) => _ = RefreshNotesAsync();
    partial void OnSearchKeywordChanged(string value) => _ = RefreshNotesAsync();
    partial void OnNotebookSearchKeywordChanged(string value) => RefreshNotebooks();

    partial void OnEditTitleChanged(string value) => ScheduleAutoSave();
    partial void OnEditBodyChanged(string value) => ScheduleAutoSave();
    partial void OnEditTagsChanged(string value) => ScheduleAutoSave();
    partial void OnIsPinnedEditChanged(bool value) => ScheduleAutoSave();

    public bool HasSelection => SelectedNote is not null;
    private bool _isTrashView;
    public bool IsTrashView
    {
        get => SelectedNotebookId == TrashNotebookId;
        set
        {
            if (value)
                SelectedNotebookId = TrashNotebookId;
            else if (SelectedNotebookId == TrashNotebookId)
                SelectedNotebookId = AllNotebookId;
        }
    }
    public bool IsInPinnedView => SelectedNotebookId == PinnedNotebookId;

    private void ScheduleAutoSave()
    {
        if (IsLoading || SelectedNote is null || _disposed) return;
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
        var note = await _service.CreateNote(SelectedNotebookId == AllNotebookId ? null : SelectedNotebookId, string.Empty, string.Empty);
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
    private async Task RenameNotebook(Guid id)
    {
        if (id == AllNotebookId || id == PinnedNotebookId || id == TrashNotebookId) return;
        var nb = Notebooks.FirstOrDefault(n => n.Id == id);
        if (nb is null) return;
        // Rename handled via dialog in view; this command placeholder kept for binding
    }

    [RelayCommand]
    private async Task DeleteNotebook(Guid id)
    {
        if (id == AllNotebookId || id == PinnedNotebookId || id == TrashNotebookId) return;
        await _service.DeleteNotebook(id);
        await RefreshNotebooks();
        if (SelectedNotebookId == id) SelectedNotebookId = AllNotebookId;
    }

    [RelayCommand]
    private async Task CreateNotebook(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        await _service.CreateNotebook(name.Trim());
        await RefreshNotebooks();
    }

    [RelayCommand]
    private async Task PinNoteFromList(Guid? id)
    {
        if (id is null) return;
        var note = Notes.FirstOrDefault(n => n.Id == id.Value);
        if (note is null) return;
        await _service.SetPinned(note.Id, !note.IsPinned);
        note.IsPinned = !note.IsPinned;
    }

    [RelayCommand]
    private async Task DeleteNoteFromList(Guid? id)
    {
        if (id is null) return;
        await _service.MoveToTrash(id.Value);
        if (SelectedNote?.Id == id.Value) SelectedNote = null;
    }

    [RelayCommand]
    private async Task RestoreNoteFromList(Guid? id)
    {
        if (id is null) return;
        await _service.Restore(id.Value);
    }

    public Task RefreshNotebooks()
    {
        return RefreshNotebooksAsync();
    }

    private async Task RefreshNotebooksAsync()
    {
        var special = Notebooks.Where(n => n.SpecialType != NotebookSpecialType.None && n.SpecialType != NotebookSpecialType.Trash).ToList();
        var trash = Notebooks.FirstOrDefault(n => n.SpecialType == NotebookSpecialType.Trash);
        var real = await _service.ListNotebooks();
        Notebooks.Clear();
        foreach (var s in special) Notebooks.Add(s);
        foreach (var nb in real) Notebooks.Add(new NotebookItemViewModel(nb.Id, nb.Name, NotebookSpecialType.None));
        if (trash is not null) Notebooks.Add(trash);
        UpdateNotebookCounts();
    }

    private void UpdateNotebookCounts()
    {
        foreach (var nb in Notebooks.Where(n => n.SpecialType == NotebookSpecialType.None))
        {
            nb.NoteCount = Notes.Count(n => n.NotebookId == nb.Id && !n.InTrash);
        }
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
        StatusMessage = IsTrashView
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
        FlushPendingSave();
        _autoSaveTimer.Change(Timeout.Infinite, Timeout.Infinite);
        _autoSaveTimer.Dispose();
        _service.NotesChanged -= OnNotesChanged;
    }
}

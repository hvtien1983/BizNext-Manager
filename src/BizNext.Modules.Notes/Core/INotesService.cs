using BizNext.Contracts.Storage;

namespace BizNext.Modules.Notes.Core;

public enum NotesChangeKind
{
    Created,
    Updated,
    Pinned,
    Trashed,
    Restored,
    Deleted,
    Emptied
}

public delegate void NotesChangedEventHandler(NotesChangeKind kind, Guid id);

public interface INotesService
{
    event NotesChangedEventHandler? NotesChanged;

    Task<Note> CreateNote(Guid? notebookId, string title, string body, string[]? tags = null, bool isPinned = false, CancellationToken ct = default);
    Task<Note> UpdateNote(Guid id, string? title = null, string? body = null, string[]? tags = null, bool? isPinned = null, CancellationToken ct = default);
    Task SetPinned(Guid id, bool pinned, CancellationToken ct = default);
    Task MoveToTrash(Guid id, CancellationToken ct = default);
    Task Restore(Guid id, CancellationToken ct = default);
    Task DeletePermanently(Guid id, CancellationToken ct = default);
    Task EmptyTrash(CancellationToken ct = default);
    Task<IReadOnlyList<Note>> ListNotes(Guid? notebookId = null, string? tag = null, string? keyword = null, bool includeTrash = false, CancellationToken ct = default);

    Task<Notebook> CreateNotebook(string name, int sortOrder = 0, CancellationToken ct = default);
    Task<Notebook> RenameNotebook(Guid id, string name, CancellationToken ct = default);
    Task DeleteNotebook(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Notebook>> ListNotebooks(CancellationToken ct = default);
    Task<IReadOnlyList<string>> ListTags(CancellationToken ct = default);
}

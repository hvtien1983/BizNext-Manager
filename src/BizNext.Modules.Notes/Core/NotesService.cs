using BizNext.Contracts.Storage;
using System.Globalization;
using System.Text;

namespace BizNext.Modules.Notes.Core;

public sealed class NotesService : INotesService
{
    private const int SchemaVersion = 1;
    private readonly IItemStore _notes;
    private readonly IItemStore _notebooks;

    public event NotesChangedEventHandler? NotesChanged;

    public NotesService(IModuleStorage storage)
    {
        _notes = storage.For("notes.note");
        _notebooks = storage.For("notes.notebook");
    }

    public async Task<Note> CreateNote(Guid? notebookId, string title, string body, string[]? tags = null, bool isPinned = false, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var note = new Note
        {
            Id = Guid.NewGuid(),
            NotebookId = notebookId,
            Title = title ?? string.Empty,
            Body = body ?? string.Empty,
            Tags = tags ?? Array.Empty<string>(),
            IsPinned = isPinned,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            DeletedAtUtc = null
        };
        await _notes.UpsertAsync(note.Id, note, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Created, note.Id);
        return note;
    }

    public async Task<Note> UpdateNote(Guid id, string? title = null, string? body = null, string[]? tags = null, bool? isPinned = null, CancellationToken ct = default)
    {
        var note = await GetNoteAsync(id, ct);
        note = note with
        {
            Title = title ?? note.Title,
            Body = body ?? note.Body,
            Tags = tags ?? note.Tags,
            IsPinned = isPinned ?? note.IsPinned,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await _notes.UpsertAsync(id, note, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Updated, id);
        return note;
    }

    public async Task SetPinned(Guid id, bool pinned, CancellationToken ct = default)
    {
        var note = await GetNoteAsync(id, ct);
        if (note.IsPinned == pinned) return;
        note = note with { IsPinned = pinned, UpdatedAtUtc = DateTimeOffset.UtcNow };
        await _notes.UpsertAsync(id, note, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Pinned, id);
    }

    public async Task MoveToTrash(Guid id, CancellationToken ct = default)
    {
        var note = await GetNoteAsync(id, ct);
        if (note.InTrash) return;
        note = note with { DeletedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow };
        await _notes.UpsertAsync(id, note, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Trashed, id);
    }

    public async Task Restore(Guid id, CancellationToken ct = default)
    {
        var note = await GetNoteAsync(id, ct);
        if (!note.InTrash) return;
        note = note with { DeletedAtUtc = null, UpdatedAtUtc = DateTimeOffset.UtcNow };
        await _notes.UpsertAsync(id, note, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Restored, id);
    }

    public async Task DeletePermanently(Guid id, CancellationToken ct = default)
    {
        var note = await GetNoteAsync(id, ct);
        await _notes.DeleteAsync(id, ct);
        NotesChanged?.Invoke(NotesChangeKind.Deleted, id);
    }

    public async Task EmptyTrash(CancellationToken ct = default)
    {
        var trashed = (await ListNotes(includeTrash: true, ct: ct)).Where(n => n.InTrash).ToList();
        foreach (var note in trashed)
        {
            await _notes.DeleteAsync(note.Id, ct);
        }
        NotesChanged?.Invoke(NotesChangeKind.Emptied, Guid.Empty);
    }

    public async Task<IReadOnlyList<Note>> ListNotes(Guid? notebookId = null, string? tag = null, string? keyword = null, bool includeTrash = false, CancellationToken ct = default)
    {
        var all = await LoadAllNotesAsync(ct);
        var normalizedTag = Normalize(tag);
        var normalizedKeyword = Normalize(keyword);

        var query = all.AsEnumerable();
        if (!includeTrash) query = query.Where(n => !n.InTrash);
        if (notebookId is not null) query = query.Where(n => n.NotebookId == notebookId);
        if (normalizedTag.Length > 0) query = query.Where(n => n.Tags.Any(t => Normalize(t).Equals(normalizedTag, StringComparison.OrdinalIgnoreCase)));
        if (normalizedKeyword.Length > 0) query = query.Where(n => Normalize(n.Title).Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase) || Normalize(n.Body).Contains(normalizedKeyword, StringComparison.OrdinalIgnoreCase));

        return query.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAtUtc).ToList();
    }

    public Task<Notebook> CreateNotebook(string name, int sortOrder = 0, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var notebook = new Notebook
        {
            Id = Guid.NewGuid(),
            Name = name ?? string.Empty,
            CreatedAtUtc = now,
            SortOrder = sortOrder
        };
        return CreateNotebookCore(notebook, ct);
    }

    private async Task<Notebook> CreateNotebookCore(Notebook notebook, CancellationToken ct)
    {
        await _notebooks.UpsertAsync(notebook.Id, notebook, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Created, notebook.Id);
        return notebook;
    }

    public async Task<Notebook> RenameNotebook(Guid id, string name, CancellationToken ct = default)
    {
        var notebook = await GetNotebookAsync(id, ct);
        notebook = notebook with { Name = name ?? string.Empty };
        await _notebooks.UpsertAsync(id, notebook, SchemaVersion, ct);
        NotesChanged?.Invoke(NotesChangeKind.Updated, id);
        return notebook;
    }

    public async Task DeleteNotebook(Guid id, CancellationToken ct = default)
    {
        await GetNotebookAsync(id, ct);

        var notes = await LoadAllNotesAsync(ct);
        foreach (var note in notes.Where(n => n.NotebookId == id))
        {
            await _notes.UpsertAsync(note.Id, note with { NotebookId = null }, SchemaVersion, ct);
        }

        await _notebooks.DeleteAsync(id, ct);
        NotesChanged?.Invoke(NotesChangeKind.Deleted, id);
    }

    public async Task<IReadOnlyList<Notebook>> ListNotebooks(CancellationToken ct = default)
    {
        var all = await LoadAllNotebooksAsync(ct);
        return all.OrderBy(n => n.SortOrder).ThenBy(n => n.Name, StringComparer.Ordinal).ToList();
    }

    public async Task<IReadOnlyList<string>> ListTags(CancellationToken ct = default)
    {
        var all = await LoadAllNotesAsync(ct);
        return all.Where(n => !n.InTrash)
            .SelectMany(n => n.Tags)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t, StringComparer.Ordinal)
            .ToList();
    }

    private async Task<Note> GetNoteAsync(Guid id, CancellationToken ct)
    {
        var stored = await _notes.GetAsync<Note>(id, ct);
        return stored?.Value ?? throw new KeyNotFoundException($"Note {id} không tồn tại.");
    }

    private async Task<Notebook> GetNotebookAsync(Guid id, CancellationToken ct)
    {
        var stored = await _notebooks.GetAsync<Notebook>(id, ct);
        return stored?.Value ?? throw new KeyNotFoundException($"Notebook {id} không tồn tại.");
    }

    private async Task<List<Note>> LoadAllNotesAsync(CancellationToken ct)
    {
        var list = new List<Note>();
        int offset = 0;
        const int limit = 1000;
        while (true)
        {
            var page = (await _notes.ListAsync<Note>(limit, offset, ct)).Select(s => s.Value!).Where(v => v is not null).ToList();
            list.AddRange(page);
            if (page.Count < limit) break;
            offset += limit;
        }
        return list;
    }

    private async Task<List<Notebook>> LoadAllNotebooksAsync(CancellationToken ct)
    {
        var list = new List<Notebook>();
        int offset = 0;
        const int limit = 1000;
        while (true)
        {
            var page = (await _notebooks.ListAsync<Notebook>(limit, offset, ct)).Select(s => s.Value!).Where(v => v is not null).ToList();
            list.AddRange(page);
            if (page.Count < limit) break;
            offset += limit;
        }
        return list;
    }

    private static string Normalize(string? text)
    {
        if (text is null) return string.Empty;
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString();
    }
}

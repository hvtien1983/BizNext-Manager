using BizNext.Modules.Notes.Core;
using BizNext.Tests.TestSupport;
using BizNext.Infrastructure.Local;
using System.IO;
using Xunit;

namespace BizNext.Tests.Notes.Core;

public sealed class NotesServiceTests
{
    private static async Task<NotesService> CreateServiceAsync(LocalDatabase db)
    {
        var storage = new ModuleStorage(db);
        return new NotesService(storage);
    }

    [Fact]
    public async Task CreateAndReadNote()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var note = await service.CreateNote(null, "Tiêu đề", "Nội dung", ["urgent", "work"], isPinned: true);

        Assert.Equal("Tiêu đề", note.Title);
        Assert.Equal("Nội dung", note.Body);
        Assert.Equal(["urgent", "work"], note.Tags);
        Assert.True(note.IsPinned);
        Assert.False(note.InTrash);
        Assert.NotEqual(Guid.Empty, note.Id);

        var list = await service.ListNotes();
        Assert.Single(list);
        Assert.Equal(note.Id, list[0].Id);
    }

    [Fact]
    public async Task UpdateNotePreservesUnchangedFields()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var note = await service.CreateNote(null, "T", "B");
        var updated = await service.UpdateNote(note.Id, title: "T mới");

        Assert.Equal("T mới", updated.Title);
        Assert.Equal("B", updated.Body);
        Assert.True(updated.UpdatedAtUtc > note.UpdatedAtUtc);
    }

    [Fact]
    public async Task UpdateMissingNoteThrows()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateNote(Guid.NewGuid(), title: "x"));
    }

    [Fact]
    public async Task SetPinnedChangesOrder()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var a = await service.CreateNote(null, "A", "x");
        await Task.Delay(25);
        var b = await service.CreateNote(null, "B", "x");

        var list = await service.ListNotes();
        Assert.Equal(b.Id, list[0].Id);

        await service.SetPinned(a.Id, true);
        list = await service.ListNotes();
        Assert.Equal(a.Id, list[0].Id);
        Assert.Equal(b.Id, list[1].Id);
    }

    [Fact]
    public async Task TrashIsNotPermanentDelete()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var note = await service.CreateNote(null, "T", "B");
        await service.MoveToTrash(note.Id);

        var active = await service.ListNotes();
        Assert.Empty(active);

        var trashed = await service.ListNotes(includeTrash: true);
        Assert.Single(trashed);
        Assert.True(trashed[0].InTrash);

        await service.Restore(note.Id);
        active = await service.ListNotes();
        Assert.Single(active);
        Assert.False(active[0].InTrash);

        await service.DeletePermanently(note.Id);
        Assert.Empty(await service.ListNotes(includeTrash: true));
    }

    [Fact]
    public async Task EmptyTrashRemovesAllTrashed()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var a = await service.CreateNote(null, "A", "x");
        var b = await service.CreateNote(null, "B", "x");
        await service.MoveToTrash(a.Id);
        await service.MoveToTrash(b.Id);

        await service.EmptyTrash();

        Assert.Empty(await service.ListNotes(includeTrash: true));
        Assert.Empty(await service.ListNotebooks());
    }

    [Fact]
    public async Task DeleteNotebookKeepsNotes()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var notebook = await service.CreateNotebook("Sổ", 5);
        var note = await service.CreateNote(notebook.Id, "T", "B");

        await service.DeleteNotebook(notebook.Id);

        Assert.Empty(await service.ListNotebooks());
        var notes = await service.ListNotes();
        Assert.Single(notes);
        Assert.Null(notes[0].NotebookId);
        Assert.Equal("T", notes[0].Title);
    }

    [Fact]
    public async Task DeleteMissingNotebookThrows()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteNotebook(Guid.NewGuid()));
    }

    [Fact]
    public async Task SearchIsCaseAndDiacriticInsensitive()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        await service.CreateNote(null, "Tiếng Việt", "Nội dung tiếng Việt.");
        await service.CreateNote(null, "Hello World", "body");

        var byKeyword = await service.ListNotes(keyword: "tieng viet");
        Assert.Single(byKeyword);
        Assert.Equal("Tiếng Việt", byKeyword[0].Title);

        var byBody = await service.ListNotes(keyword: "BODY");
        Assert.Single(byBody);
        Assert.Equal("Hello World", byBody[0].Title);

        var all = await service.ListNotes();
        Assert.Equal(2, all.Count);
    }

    [Fact]
    public async Task FilterByTagAndNotebook()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var notebook = await service.CreateNotebook("Sổ", 0);
        await service.CreateNote(notebook.Id, "A", "x", ["urgent"]);
        await service.CreateNote(null, "B", "x", ["work"]);
        await service.CreateNote(null, "C", "x", ["urgent", "work"]);

        var urgent = await service.ListNotes(tag: "URGENT");
        Assert.Equal(2, urgent.Count);

        var inNotebook = await service.ListNotes(notebookId: notebook.Id);
        Assert.Single(inNotebook);
        Assert.Equal("A", inNotebook[0].Title);
    }

    [Fact]
    public async Task ListTagsReturnsDistinctTags()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        await service.CreateNote(null, "A", "x", ["urgent", "work"]);
        await service.CreateNote(null, "B", "x", ["Work", "home"]);

        var tags = await service.ListTags();
        Assert.Equal(["home", "urgent", "work"], tags);
    }

    [Fact]
    public async Task NotesChangedRaisedForKeyOperations()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);
        var events = new List<(NotesChangeKind, Guid)>();
        service.NotesChanged += (kind, id) => events.Add((kind, id));

        var note = await service.CreateNote(null, "T", "B");
        await service.SetPinned(note.Id, true);
        await service.MoveToTrash(note.Id);
        await service.DeletePermanently(note.Id);

        Assert.Equal(
        [
            (NotesChangeKind.Created, note.Id),
            (NotesChangeKind.Pinned, note.Id),
            (NotesChangeKind.Trashed, note.Id),
            (NotesChangeKind.Deleted, note.Id)
        ], events);
    }

    [Fact]
    public async Task NotebookCrudAndOrder()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var service = await CreateServiceAsync(db);

        var a = await service.CreateNotebook("B", 10);
        var b = await service.CreateNotebook("A", 5);

        var list = await service.ListNotebooks();
        Assert.Equal([b.Id, a.Id], list.Select(n => n.Id).ToList());

        var renamed = await service.RenameNotebook(b.Id, "A mới");
        Assert.Equal("A mới", renamed.Name);
        Assert.Equal("B", (await service.ListNotebooks())[1].Name);
    }
}

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BizNext.Infrastructure.Local;
using BizNext.Infrastructure.Storage;
using BizNext.Modules.Notes.Core;
using BizNext.Modules.Notes.ViewModels;
using BizNext.Tests.TestSupport;
using Xunit;

namespace BizNext.Tests.Notes.Ui;

public sealed class NotesViewModelTests : IDisposable
{
    private readonly TemporaryDirectory _temp = new();
    private readonly LocalDatabase _db;
    private readonly INotesService _service;

    public NotesViewModelTests()
    {
        var dir = Path.Combine(_temp.Path, "data.db");
        _db = new LocalDatabase(dir);
        var storage = new ModuleStorage(_db);
        _service = new NotesService(storage);
    }

    public void Dispose()
    {
        _db.Dispose();
        _temp.Dispose();
    }

    private async Task<NotesViewModel> CreateVmAsync()
    {
        var vm = new NotesViewModel(_service);
        await vm.InitializeAsync();
        return vm;
    }

    private async Task<Note> CreateNoteAsync(string title, string body, string[]? tags = null)
        => await _service.CreateNote(null, title, body, tags);

    [Fact]
    public async Task Auto_save_writes_once_and_not_twice()
    {
        var updated = 0;
        _service.NotesChanged += (kind, _) => { if (kind == NotesChangeKind.Updated) updated++; };

        var vm = await CreateVmAsync();
        await CreateNoteAsync("Tieu de", "Noi dung");
        var note = (await _service.ListNotes()).First();
        vm.SelectedNote = vm.Notes.First(n => n.Id == note.Id);

        vm.EditTitle = "Da sua";
        await Task.Delay(1200);
        Assert.Equal(1, updated);

        vm.SaveNoteCommand.Execute(null);
        await Task.Delay(300);
        Assert.Equal(1, updated);
    }

    [Fact]
    public async Task Filter_by_notebook_tag_and_search()
    {
        var vm = await CreateVmAsync();
        var nb1 = await _service.CreateNotebook("Nb1");
        var nb2 = await _service.CreateNotebook("Nb2");
        await _service.CreateNote(nb1.Id, "A", "x", tags: ["tag-a"]);
        await _service.CreateNote(nb2.Id, "B", "y", tags: ["tag-b"]);
        await _service.CreateNote(null, "C lambda", "z", tags: ["tag-a"]);

        vm.SelectedNotebookId = nb1.Id;
        await vm.RefreshNotesAsync();
        Assert.Single(vm.Notes);

        vm.SelectedNotebookId = null;
        vm.SelectedTag = "tag-a";
        await vm.RefreshNotesAsync();
        Assert.Equal(2, vm.Notes.Count);

        vm.SelectedTag = string.Empty;
        vm.SearchKeyword = "lambda";
        await vm.RefreshNotesAsync();
        Assert.Single(vm.Notes);
        Assert.Equal("C lambda", vm.Notes[0].Title);
    }

    [Fact]
    public async Task Switching_note_updates_editor()
    {
        var vm = await CreateVmAsync();
        var n1 = await CreateNoteAsync("N1", "body1");
        var n2 = await CreateNoteAsync("N2", "body2");

        vm.SelectedNote = vm.Notes.First(n => n.Id == n1.Id);
        Assert.Equal("N1", vm.EditTitle);
        Assert.Equal("body1", vm.EditBody);

        vm.SelectedNote = vm.Notes.First(n => n.Id == n2.Id);
        Assert.Equal("N2", vm.EditTitle);
        Assert.Equal("body2", vm.EditBody);
    }

    [Fact]
    public async Task Trash_move_restore_delete_permanent_and_empty()
    {
        var vm = await CreateVmAsync();
        var note = await CreateNoteAsync("X", "body");

        vm.SelectedNote = vm.Notes.First(n => n.Id == note.Id);
        vm.MoveToTrashCommand.Execute(null);
        await vm.RefreshNotesAsync();
        Assert.Empty(vm.Notes);

        vm.SelectedNotebookId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        await vm.RefreshNotesAsync();
        Assert.Single(vm.Notes);

        vm.RestoreNoteCommand.Execute(null);
        await vm.RefreshNotesAsync();
        vm.SelectedNotebookId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        await vm.RefreshNotesAsync();
        Assert.Single(vm.Notes);

        vm.SelectedNote = vm.Notes.First();
        vm.DeletePermanentlyCommand.Execute(note.Id);
        await vm.RefreshNotesAsync();
        Assert.Empty(vm.Notes);

        await CreateNoteAsync("T1", "b1");
        await CreateNoteAsync("T2", "b2");
        var all = await _service.ListNotes(includeTrash: true);
        foreach (var n in all.Where(n => !n.InTrash))
            await _service.MoveToTrash(n.Id);
        vm.EmptyTrashCommand.Execute(null);
        await Task.Delay(300);
        Assert.Empty(await _service.ListNotes(includeTrash: true));
    }
}

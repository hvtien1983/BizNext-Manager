using BizNext.Contracts.Storage;
using BizNext.Infrastructure.Local;
using BizNext.Tests.TestSupport;
using System.IO;

namespace BizNext.Tests.Modules;

public sealed class ModuleStorageTests
{
    [Fact]
    public async Task CrudAndRevisionAndSizeBytes()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var store = new ModuleStorage(db).For("notes");
        var id = Guid.NewGuid();
        await store.UpsertAsync(id, "xin chào", 1);
        var item = await store.GetAsync<string>(id);
        Assert.NotNull(item);
        Assert.Equal("xin chào", item!.Value);
        // revision check via direct db
        using var conn = db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT LocalRevision, SizeBytes FROM LocalItems WHERE ItemId=@id;";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        Assert.Equal(1, r.GetInt32(0));
        Assert.True(r.GetInt32(1) > 0);
        await store.UpsertAsync(id, "xin chào 2", 1);
        using var conn2 = db.Open();
        using var cmd2 = conn2.CreateCommand();
        cmd2.CommandText = "SELECT LocalRevision FROM LocalItems WHERE ItemId=@id;";
        cmd2.Parameters.AddWithValue("@id", id.ToString());
        Assert.Equal(2, Convert.ToInt32(await cmd2.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task SoftDeleteHidesItem()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var store = new ModuleStorage(db).For("notes");
        var id = Guid.NewGuid();
        await store.UpsertAsync(id, "x", 1);
        await store.DeleteAsync(id);
        Assert.Null(await store.GetAsync<string>(id));
        var list = await store.ListAsync<string>(10, 0);
        Assert.Empty(list);
    }

    [Fact]
    public async Task ModuleIsolation()
    {
        using var temp = new TemporaryDirectory();
        using var db = new LocalDatabase(Path.Combine(temp.Path, "data.db"));
        var a = new ModuleStorage(db).For("a");
        var b = new ModuleStorage(db).For("b");
        var id = Guid.NewGuid();
        await a.UpsertAsync(id, "secret", 1);
        Assert.Null(await b.GetAsync<string>(id));
    }

    [Fact]
    public async Task MigrationRerunNoError()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "data.db");
        using var db = new LocalDatabase(path);
        using (var c = db.Open()) { }
        using (var c2 = new LocalDatabase(path).Open()) { }
        using var conn = new LocalDatabase(path).Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA user_version;";
        Assert.Equal(1, Convert.ToInt32(await cmd.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task CorruptDbRenamed()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "data.db");
        await File.WriteAllTextAsync(path, "not a db");
        using var db = new LocalDatabase(path);
        using var conn = db.Open();
        Assert.True(File.Exists(path));
        Assert.True(Directory.GetFiles(temp.Path, "data.db.corrupt-*").Length > 0);
    }
}

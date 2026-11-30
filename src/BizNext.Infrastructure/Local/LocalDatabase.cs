using BizNext.Contracts.Storage;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace BizNext.Infrastructure.Local;

public sealed class LocalDatabase : IDisposable
{
    private readonly string _dbPath;
    public LocalDatabase(string dbPath) { _dbPath = dbPath; }
    public SqliteConnection Open()
    {
        var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;";
        cmd.ExecuteNonQuery();
        return conn;
    }
    public void Dispose() { }
}

public sealed class LocalItemRepository : IItemStore
{
    private readonly LocalDatabase _db;
    public LocalItemRepository(LocalDatabase db) { _db = db; }
    public Task UpsertAsync<T>(Guid id, T value, int schemaVersion, CancellationToken ct = default) => Task.CompletedTask;
    public Task<StoredItem<T>?> GetAsync<T>(Guid id, CancellationToken ct = default) => Task.FromResult<StoredItem<T>?>(null);
    public Task<IReadOnlyList<StoredItem<T>>> ListAsync<T>(int limit, int offset, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<StoredItem<T>>>(Array.Empty<StoredItem<T>>());
    public Task DeleteAsync(Guid id, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class ModuleStorage : IModuleStorage
{
    private readonly LocalDatabase _db;
    public ModuleStorage(LocalDatabase db) { _db = db; }
    public IItemStore For(string moduleCode) => new LocalItemRepository(_db);
}
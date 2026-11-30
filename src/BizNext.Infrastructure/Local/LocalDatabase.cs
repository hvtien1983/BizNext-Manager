using BizNext.Contracts.Storage;
using Microsoft.Data.Sqlite;
using System.IO;
using System.Text;
using System.Text.Json;

namespace BizNext.Infrastructure.Local;

public sealed class LocalDatabase : IDisposable
{
    private readonly string _dbPath;
    public LocalDatabase(string dbPath) { _dbPath = dbPath; }
    public string DbPath => _dbPath;

    public SqliteConnection Open()
    {
        SqliteConnection? conn = null;
        try
        {
            conn = new SqliteConnection($"Data Source={_dbPath}");
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;";
            cmd.ExecuteNonQuery();
            Migrate(conn);
            return conn;
        }
        catch (SqliteException)
        {
            conn?.Dispose();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            var corrupt = _dbPath + $".corrupt-{DateTime.UtcNow:yyyyMMdd}";
            try { if (File.Exists(_dbPath)) File.Move(_dbPath, corrupt, overwrite: true); } catch { }
            var conn2 = new SqliteConnection($"Data Source={_dbPath}");
            conn2.Open();
            using var cmd = conn2.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON;";
            cmd.ExecuteNonQuery();
            Migrate(conn2);
            return conn2;
        }
    }

    private static void Migrate(SqliteConnection conn)
    {
        using var verCmd = conn.CreateCommand();
        verCmd.CommandText = "PRAGMA user_version;";
        var version = Convert.ToInt32(verCmd.ExecuteScalar());
        if (version >= 1) return;

        using var tx = conn.BeginTransaction();
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS LocalItems (
  ItemId TEXT PRIMARY KEY,
  ScopeType TEXT NOT NULL,
  ScopeId TEXT NOT NULL,
  ModuleCode TEXT NOT NULL,
  PayloadJson TEXT NOT NULL,
  PayloadSchemaVersion INTEGER NOT NULL,
  SizeBytes INTEGER NOT NULL,
  LocalRevision INTEGER NOT NULL,
  ClientMutationId TEXT NOT NULL,
  BaseServerVersion INTEGER NOT NULL DEFAULT 0,
  SyncState TEXT NOT NULL,
  ConflictServerPayloadJson TEXT NULL,
  ConflictServerVersion INTEGER NULL,
  IsDeleted INTEGER NOT NULL,
  UpdatedAtUtc TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS IX_LocalItems_Scope_Module_Deleted ON LocalItems(ScopeType, ScopeId, ModuleCode, IsDeleted);
CREATE INDEX IF NOT EXISTS IX_LocalItems_Scope_Sync ON LocalItems(ScopeType, ScopeId, SyncState);
CREATE TABLE IF NOT EXISTS SyncCursors (
  ScopeType TEXT NOT NULL,
  ScopeId TEXT NOT NULL,
  LastServerVersion INTEGER NOT NULL,
  LastSyncedAtUtc TEXT NULL,
  IsInitialSyncDone INTEGER NOT NULL,
  PRIMARY KEY (ScopeType, ScopeId)
);";
            cmd.ExecuteNonQuery();
        }
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "PRAGMA user_version = 1;";
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); }
}

public sealed class LocalItemRepository : IItemStore
{
    private readonly LocalDatabase _db;
    private readonly string _moduleCode;
    private const string ScopeType = "Personal";
    private static readonly Guid ScopeId = Guid.Empty;

    public LocalItemRepository(LocalDatabase db, string moduleCode)
    {
        _db = db;
        _moduleCode = moduleCode;
    }

    public async Task UpsertAsync<T>(Guid id, T value, int schemaVersion, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(value);
        var size = Encoding.UTF8.GetByteCount(json);
        using var conn = _db.Open();
        using var tx = conn.BeginTransaction();
        int revision = 1;
        using (var sel = conn.CreateCommand())
        {
            sel.Transaction = tx;
            sel.CommandText = "SELECT LocalRevision FROM LocalItems WHERE ItemId=@id;";
            sel.Parameters.AddWithValue("@id", id.ToString());
            var r = await sel.ExecuteScalarAsync(ct);
            if (r is not null && r != DBNull.Value) revision = Convert.ToInt32(r) + 1;
        }
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
INSERT INTO LocalItems (ItemId, ScopeType, ScopeId, ModuleCode, PayloadJson, PayloadSchemaVersion, SizeBytes, LocalRevision, ClientMutationId, BaseServerVersion, SyncState, ConflictServerPayloadJson, ConflictServerVersion, IsDeleted, UpdatedAtUtc)
VALUES (@id,@scopeType,@scopeId,@module,@json,@ver,@size,@rev,@cmid,0,'LocalOnly',NULL,NULL,0,@updated)
ON CONFLICT(ItemId) DO UPDATE SET
  PayloadJson=@json, PayloadSchemaVersion=@ver, SizeBytes=@size, LocalRevision=@rev, ClientMutationId=@cmid, UpdatedAtUtc=@updated, IsDeleted=0, SyncState='LocalOnly';";
            cmd.Parameters.AddWithValue("@id", id.ToString());
            cmd.Parameters.AddWithValue("@scopeType", ScopeType);
            cmd.Parameters.AddWithValue("@scopeId", ScopeId.ToString());
            cmd.Parameters.AddWithValue("@module", _moduleCode);
            cmd.Parameters.AddWithValue("@json", json);
            cmd.Parameters.AddWithValue("@ver", schemaVersion);
            cmd.Parameters.AddWithValue("@size", size);
            cmd.Parameters.AddWithValue("@rev", revision);
            cmd.Parameters.AddWithValue("@cmid", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@updated", DateTimeOffset.UtcNow.ToString("O"));
            await cmd.ExecuteNonQueryAsync(ct);
        }
        tx.Commit();
    }

    public async Task<StoredItem<T>?> GetAsync<T>(Guid id, CancellationToken ct = default)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT PayloadJson, PayloadSchemaVersion, UpdatedAtUtc, IsDeleted FROM LocalItems WHERE ItemId=@id AND ModuleCode=@module AND ScopeType=@st AND ScopeId=@sid;";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        cmd.Parameters.AddWithValue("@module", _moduleCode);
        cmd.Parameters.AddWithValue("@st", ScopeType);
        cmd.Parameters.AddWithValue("@sid", ScopeId.ToString());
        using var r = await cmd.ExecuteReaderAsync(ct);
        if (await r.ReadAsync(ct))
        {
            if (r.GetInt32(3) == 1) return null;
            var json = r.GetString(0);
            var ver = r.GetInt32(1);
            var updated = DateTimeOffset.Parse(r.GetString(2));
            var val = JsonSerializer.Deserialize<T>(json)!;
            return new StoredItem<T>(id, val, ver, updated);
        }
        return null;
    }

    public async Task<IReadOnlyList<StoredItem<T>>> ListAsync<T>(int limit, int offset, CancellationToken ct = default)
    {
        var list = new List<StoredItem<T>>();
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT ItemId, PayloadJson, PayloadSchemaVersion, UpdatedAtUtc FROM LocalItems WHERE ModuleCode=@module AND ScopeType=@st AND ScopeId=@sid AND IsDeleted=0 LIMIT @limit OFFSET @offset;";
        cmd.Parameters.AddWithValue("@module", _moduleCode);
        cmd.Parameters.AddWithValue("@st", ScopeType);
        cmd.Parameters.AddWithValue("@sid", ScopeId.ToString());
        cmd.Parameters.AddWithValue("@limit", limit);
        cmd.Parameters.AddWithValue("@offset", offset);
        using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var id = Guid.Parse(r.GetString(0));
            var json = r.GetString(1);
            var ver = r.GetInt32(2);
            var updated = DateTimeOffset.Parse(r.GetString(3));
            var val = JsonSerializer.Deserialize<T>(json)!;
            list.Add(new StoredItem<T>(id, val, ver, updated));
        }
        return list;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        using var conn = _db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE LocalItems SET IsDeleted=1, SyncState='LocalOnly', UpdatedAtUtc=@u WHERE ItemId=@id AND ModuleCode=@module;";
        cmd.Parameters.AddWithValue("@id", id.ToString());
        cmd.Parameters.AddWithValue("@module", _moduleCode);
        cmd.Parameters.AddWithValue("@u", DateTimeOffset.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct);
    }
}

public sealed class ModuleStorage : IModuleStorage
{
    private readonly LocalDatabase _db;
    public ModuleStorage(LocalDatabase db) { _db = db; }
    public IItemStore For(string moduleCode) => new LocalItemRepository(_db, moduleCode);
}
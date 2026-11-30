namespace BizNext.Contracts.Storage;

public interface IModuleStorage
{
    IItemStore For(string moduleCode);
}

public interface IItemStore
{
    Task UpsertAsync<T>(Guid id, T value, int schemaVersion, CancellationToken ct = default);
    Task<StoredItem<T>?> GetAsync<T>(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<StoredItem<T>>> ListAsync<T>(int limit, int offset, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public sealed record StoredItem<T>(Guid Id, T Value, int SchemaVersion, DateTimeOffset UpdatedAtUtc);
namespace WorkLog.Infrastructure.Persistence.IndexedDb;

public interface IIndexedDbKeyValueStore
{
    ValueTask InitializeAsync(CancellationToken cancellationToken = default);

    ValueTask<string?> GetStringAsync(string key, CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyList<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default);

    ValueTask SetStringAsync(string key, string value, CancellationToken cancellationToken = default);
}
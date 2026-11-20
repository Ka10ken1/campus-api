using CampusApi.Data;

namespace CampusApi.Api.Common.Indexes;

public abstract class IndexBase<TKey, TValue>(IServiceScopeFactory scopeFactory) : IIndex
    where TKey : notnull
{
    private readonly SemaphoreSlim _loadLock = new(1, 1);

    private volatile IReadOnlyDictionary<TKey, TValue>? _entries;
    private long _version;

    public abstract string Name { get; }

    public async Task<TValue> GetAsync(TKey key, CancellationToken cancellationToken)
    {
        var entries = _entries ?? await LoadIfEmptyAsync(cancellationToken);

        return entries.TryGetValue(key, out var value)
            ? value
            : throw new KeyNotFoundException($"Index '{Name}' has no entry for '{key}'.");
    }

    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        await _loadLock.WaitAsync(cancellationToken);

        try
        {
            await LoadAndStoreAsync(cancellationToken);
        }
        finally
        {
            _loadLock.Release();
        }
    }

    public void Reset()
    {
        Interlocked.Increment(ref _version);

        _entries = null;
    }

    protected abstract Task<IReadOnlyDictionary<TKey, TValue>> LoadAsync(CampusDbContext dbContext, CancellationToken cancellationToken);

    private async Task<IReadOnlyDictionary<TKey, TValue>> LoadIfEmptyAsync(CancellationToken cancellationToken)
    {
        await _loadLock.WaitAsync(cancellationToken);

        try
        {
            return _entries ?? await LoadAndStoreAsync(cancellationToken);
        }
        finally
        {
            _loadLock.Release();
        }
    }

    private async Task<IReadOnlyDictionary<TKey, TValue>> LoadAndStoreAsync(CancellationToken cancellationToken)
    {
        var version = Interlocked.Read(ref _version);

        await using var scope = scopeFactory.CreateAsyncScope();

        var entries = await LoadAsync(scope.ServiceProvider.GetRequiredService<CampusDbContext>(), cancellationToken);

        if (Interlocked.Read(ref _version) == version)
        {
            _entries = entries;
        }

        return entries;
    }
}

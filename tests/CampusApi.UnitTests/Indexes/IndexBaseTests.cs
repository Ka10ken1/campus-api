using CampusApi.Api.Common.Indexes;
using CampusApi.Data;
using CampusApi.UnitTests.Helpers;
using Microsoft.Extensions.DependencyInjection;

namespace CampusApi.UnitTests.Indexes;

public class IndexBaseTests
{
    private sealed class CountingIndex(IServiceScopeFactory scopeFactory) : IndexBase<string, int>(scopeFactory)
    {
        private int _loads;

        public int Loads => _loads;

        public int Value { get; set; } = 1;

        public TaskCompletionSource? Gate { get; set; }

        public override string Name => nameof(CountingIndex);

        protected override async Task<IReadOnlyDictionary<string, int>> LoadAsync(CampusDbContext dbContext, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _loads);

            var value = Value;

            if (Gate is not null)
            {
                await Gate.Task;
            }

            return new Dictionary<string, int> { ["key"] = value };
        }
    }

    private readonly CountingIndex _index = new(new ServiceCollection()
        .AddScoped(_ => TestDb.Create())
        .BuildServiceProvider()
        .GetRequiredService<IServiceScopeFactory>());

    [Fact]
    public async Task Loads_on_first_get_and_reuses_the_data_after()
    {
        Assert.Equal(1, await _index.GetAsync("key", CancellationToken.None));
        Assert.Equal(1, await _index.GetAsync("key", CancellationToken.None));

        Assert.Equal(1, _index.Loads);
    }

    [Fact]
    public async Task Reset_makes_the_next_get_load_again()
    {
        await _index.GetAsync("key", CancellationToken.None);
        _index.Value = 2;

        _index.Reset();

        Assert.Equal(2, await _index.GetAsync("key", CancellationToken.None));
        Assert.Equal(2, _index.Loads);
    }

    [Fact]
    public async Task Refresh_reloads_at_once()
    {
        await _index.GetAsync("key", CancellationToken.None);
        _index.Value = 3;

        await _index.RefreshAsync(CancellationToken.None);

        Assert.Equal(2, _index.Loads);
        Assert.Equal(3, await _index.GetAsync("key", CancellationToken.None));
        Assert.Equal(2, _index.Loads);
    }

    [Fact]
    public async Task Parallel_gets_on_an_empty_index_load_it_once()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => _index.GetAsync("key", CancellationToken.None))));

        Assert.All(results, x => Assert.Equal(1, x));
        Assert.Equal(1, _index.Loads);
    }

    [Fact]
    public async Task A_reset_during_a_load_is_not_overwritten_by_the_stale_data()
    {
        _index.Gate = new TaskCompletionSource();
        var loading = _index.GetAsync("key", CancellationToken.None);

        _index.Value = 5;
        _index.Reset();
        _index.Gate.SetResult();
        await loading;
        _index.Gate = null;

        Assert.Equal(5, await _index.GetAsync("key", CancellationToken.None));
        Assert.Equal(2, _index.Loads);
    }

    [Fact]
    public async Task A_missing_key_throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _index.GetAsync("other", CancellationToken.None));
    }
}

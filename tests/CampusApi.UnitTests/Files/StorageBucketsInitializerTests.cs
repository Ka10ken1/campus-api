using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.UnitTests.Files;

public class StorageBucketsInitializerTests
{
    private readonly IFileStorage _fileStorage = Substitute.For<IFileStorage>();
    private readonly ServiceProvider _services;

    public StorageBucketsInitializerTests()
    {
        var databaseName = Guid.NewGuid().ToString();

        _services = new ServiceCollection()
            .AddDbContext<CampusDbContext>(options => options.UseInMemoryDatabase(databaseName))
            .BuildServiceProvider();

        using var scope = _services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CampusDbContext>();
        dbContext.FileBuckets.AddRange(
            new FileBucket { Id = Guid.NewGuid(), Key = FileBucketKeys.Avatars },
            new FileBucket { Id = Guid.NewGuid(), Key = FileBucketKeys.ChatFiles });
        dbContext.SaveChanges();
    }

    private async Task RunAsync(bool enabled = true)
    {
        var initializer = new StorageBucketsInitializer(
            _services.GetRequiredService<IServiceScopeFactory>(),
            _fileStorage,
            Options.Create(new FileStorageOptions { CreateBucketsOnStartup = enabled }),
            NullLogger<StorageBucketsInitializer>.Instance);

        await initializer.StartAsync(CancellationToken.None);
        await initializer.ExecuteTask!;
    }

    [Fact]
    public async Task Makes_sure_every_known_bucket_and_staging_exist()
    {
        await RunAsync();

        await _fileStorage.Received(1).CreateBucketIfMissingAsync(FileBucketKeys.Avatars, Arg.Any<CancellationToken>());
        await _fileStorage.Received(1).CreateBucketIfMissingAsync(FileBucketKeys.ChatFiles, Arg.Any<CancellationToken>());
        await _fileStorage.Received(1).CreateBucketIfMissingAsync(FileBucketKeys.Staging, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Keeps_going_when_one_bucket_cannot_be_created()
    {
        _fileStorage.CreateBucketIfMissingAsync(FileBucketKeys.Avatars, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Access denied"));

        await RunAsync();

        await _fileStorage.Received(1).CreateBucketIfMissingAsync(FileBucketKeys.ChatFiles, Arg.Any<CancellationToken>());
        await _fileStorage.Received(1).CreateBucketIfMissingAsync(FileBucketKeys.Staging, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Does_nothing_when_turned_off()
    {
        await RunAsync(enabled: false);

        await _fileStorage.DidNotReceiveWithAnyArgs().CreateBucketIfMissingAsync(default!, default);
    }
}

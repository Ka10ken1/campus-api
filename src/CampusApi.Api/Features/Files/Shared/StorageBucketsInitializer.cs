using CampusApi.Data;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusApi.Api.Features.Files.Shared;

public class StorageBucketsInitializer(
    IServiceScopeFactory scopeFactory,
    IFileStorage fileStorage,
    IOptions<FileStorageOptions> options,
    ILogger<StorageBucketsInitializer> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.CreateBucketsOnStartup)
        {
            return;
        }

        List<string> bucketKeys;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CampusDbContext>();

            bucketKeys = await dbContext.FileBuckets.Select(x => x.Key).ToListAsync(stoppingToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Could not read the storage buckets to create.");

            return;
        }

        foreach (var bucketKey in bucketKeys.Append(FileBucketKeys.Staging).Distinct())
        {
            try
            {
                if (await fileStorage.CreateBucketIfMissingAsync(bucketKey, stoppingToken))
                {
                    logger.LogInformation("Created storage bucket {Bucket}.", bucketKey);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Could not create storage bucket {Bucket}. Create it by hand or give the storage key permission to create buckets.", bucketKey);
            }
        }
    }
}

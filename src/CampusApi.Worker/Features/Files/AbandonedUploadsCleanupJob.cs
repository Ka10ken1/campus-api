using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums.Files;
using CampusApi.Storage;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.Files;

public class AbandonedUploadsCleanupJob(
    CampusDbContext dbContext,
    IFileStorage fileStorage,
    TimeProvider timeProvider,
    ILogger<AbandonedUploadsCleanupJob> logger
)
{
    public const string JobId = "cleanup-abandoned-uploads";

    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(1);

    private const int BatchSize = 200;

    [DisableConcurrentExecution(600)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var cutoff = now - KeepFor;

        var abandoned = await dbContext.FileObjects
            .Where(x => x.BucketId == null && x.Status != FileStatusEnum.Deleted && x.CreatedOn < cutoff)
            .OrderBy(x => x.CreatedOn)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var file in abandoned)
        {
            await DeleteAsync(file, now, cancellationToken);
        }
    }

    private async Task DeleteAsync(FileObject file, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            await fileStorage.DeleteObjectAsync(FileBucketKeys.Staging, file.StorageKey, cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogWarning(e, "Could not delete the abandoned upload {StorageKey}; will retry on the next run.", file.StorageKey);

            return;
        }

        file.Status = FileStatusEnum.Deleted;
        file.DeletedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

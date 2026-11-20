using CampusApi.Api.Features.Files;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.StudyPlans;

public interface IStudyPlanFiles
{
    Task<FileObject> PlaceAsync(Guid fileId, Guid userId, Guid mediaStoreId, CancellationToken cancellationToken);

    string CreateDownloadUrl(string storageKey, string? fileName);

    Task<List<FileObject>> MarkDeletedAsync(IEnumerable<Guid> fileIds, CancellationToken cancellationToken);

    Task DeleteObjectsAsync(IEnumerable<FileObject> files, CancellationToken cancellationToken);

    Task MarkMediaStoreDeletedAsync(Guid mediaStoreId, CancellationToken cancellationToken);

    Task DeleteMediaStoreObjectsAsync(Guid mediaStoreId, CancellationToken cancellationToken);
}

public class StudyPlanFiles(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IStagedFiles stagedFiles,
    IFileStorage fileStorage,
    ILogger<StudyPlanFiles> logger
) : IStudyPlanFiles
{
    public Task<FileObject> PlaceAsync(Guid fileId, Guid userId, Guid mediaStoreId, CancellationToken cancellationToken) =>
        stagedFiles.PlaceAsync(fileId, userId, FileBucketKeys.StudyPlanFiles, mediaStoreId, cancellationToken);

    public string CreateDownloadUrl(string storageKey, string? fileName) =>
        fileStorage.CreateDownloadUrl(FileBucketKeys.StudyPlanFiles, storageKey, fileName);

    public async Task<List<FileObject>> MarkDeletedAsync(IEnumerable<Guid> fileIds, CancellationToken cancellationToken)
    {
        var ids = fileIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        var now = timeProvider.GetUtcNow();

        var files = await dbContext.FileObjects
            .Where(x => ids.Contains(x.Id) && x.Status != FileStatus.Deleted)
            .ToListAsync(cancellationToken);

        foreach (var file in files)
        {
            file.Status = FileStatus.Deleted;
            file.DeletedOn = now;
        }

        return files;
    }

    public async Task DeleteObjectsAsync(IEnumerable<FileObject> files, CancellationToken cancellationToken)
    {
        foreach (var file in files)
        {
            try
            {
                await fileStorage.DeleteObjectAsync(FileBucketKeys.StudyPlanFiles, file.StorageKey, cancellationToken);
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Could not delete {Key} from {Bucket}.", file.StorageKey, FileBucketKeys.StudyPlanFiles);
            }
        }
    }

    public Task MarkMediaStoreDeletedAsync(Guid mediaStoreId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        return dbContext.FileObjects
            .Where(x => x.MediaStoreId == mediaStoreId && x.Status != FileStatus.Deleted)
            .ExecuteUpdateAsync(x => x
                .SetProperty(f => f.Status, FileStatus.Deleted)
                .SetProperty(f => f.DeletedOn, now), cancellationToken);
    }

    public async Task DeleteMediaStoreObjectsAsync(Guid mediaStoreId, CancellationToken cancellationToken)
    {
        try
        {
            await fileStorage.DeletePrefixAsync(FileBucketKeys.StudyPlanFiles, $"{mediaStoreId}/", cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Could not delete the study plan's files under {MediaStoreId}.", mediaStoreId);
        }
    }
}

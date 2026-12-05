using CampusApi.Api.Common.Exceptions;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums.Files;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Files.Shared;

public interface IFileService
{
    // Moves a finished upload out of staging into the bucket and media store of the feature using it.
    // The caller saves the changes to the returned file together with its own.
    Task<FileObject> PlaceAsync(Guid fileId, Guid userId, string bucketKey, Guid mediaStoreId, CancellationToken cancellationToken);

    Task<List<FileObject>> MarkDeletedAsync(IEnumerable<Guid> fileIds, CancellationToken cancellationToken);

    Task DeleteObjectsAsync(IEnumerable<FileObject> files, CancellationToken cancellationToken);

    Task MarkMediaStoreDeletedAsync(Guid mediaStoreId, CancellationToken cancellationToken);

    Task DeleteMediaStoreObjectsAsync(Guid mediaStoreId, CancellationToken cancellationToken);

    string GetPublicUrl(string bucketKey, string storageKey);

    string CreateDownloadUrl(string bucketKey, string storageKey, string? fileName);
}

public class FileService(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IFileStorage fileStorage,
    ILogger<FileService> logger
) : IFileService
{
    public async Task<FileObject> PlaceAsync(Guid fileId, Guid userId, string bucketKey, Guid mediaStoreId, CancellationToken cancellationToken)
    {
        var file = await dbContext.FileObjects
            .SingleOrDefaultAsync(x => x.Id == fileId && x.CreatedByUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(file, nameof(FileObject), fileId);

        if (file.BucketId is not null || file.Status == FileStatusEnum.Deleted)
        {
            throw new BadRequestException("This file was already used. Upload it again.");
        }

        if (file.Status != FileStatusEnum.Ready)
        {
            throw new BadRequestException("The file hasn't finished uploading.");
        }

        var bucket = await dbContext.FileBuckets.SingleAsync(x => x.Key == bucketKey, cancellationToken);

        if (!bucket.AllowedContentTypes.Contains(file.ContentType))
        {
            throw new BadRequestException("Files of this type can't be used here.");
        }

        if (file.SizeBytes > bucket.MaxSizeBytes)
        {
            throw new BadRequestException($"This file is too large. The limit here is {bucket.MaxSizeBytes / (1024 * 1024)} MB.");
        }

        var stagedKey = file.StorageKey;
        var key = $"{mediaStoreId}/{Path.GetFileName(stagedKey)}";

        // The upload link can still write to the staging key, so only the copy is trusted and checked.
        await fileStorage.CopyObjectAsync(FileBucketKeys.Staging, stagedKey, bucket.Key, key, cancellationToken);

        var info = await fileStorage.GetObjectInfoAsync(bucket.Key, key, cancellationToken);
        var head = await fileStorage.ReadHeadAsync(bucket.Key, key, FileSignatures.HeaderLength, cancellationToken);

        if (info is null
            || head is null
            || info.SizeBytes < 1
            || info.SizeBytes > bucket.MaxSizeBytes
            || info.ContentType != file.ContentType
            || !FileSignatures.Matches(file.ContentType, head))
        {
            file.Status = FileStatusEnum.Deleted;
            file.DeletedAt = timeProvider.GetUtcNow();

            await dbContext.SaveChangesAsync(cancellationToken);
            await DeleteObjectQuietlyAsync(bucket.Key, key, cancellationToken);
            await DeleteObjectQuietlyAsync(FileBucketKeys.Staging, stagedKey, cancellationToken);

            throw new BadRequestException("The uploaded file does not match the allowed size or type.");
        }

        await DeleteObjectQuietlyAsync(FileBucketKeys.Staging, stagedKey, cancellationToken);

        file.BucketId = bucket.Id;
        file.Bucket = bucket;
        file.MediaStoreId = mediaStoreId;
        file.StorageKey = key;
        file.SizeBytes = info.SizeBytes;

        return file;
    }

    public async Task<List<FileObject>> MarkDeletedAsync(IEnumerable<Guid> fileIds, CancellationToken cancellationToken)
    {
        var ids = fileIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        var now = timeProvider.GetUtcNow();

        var files = await dbContext.FileObjects
            .Include(x => x.Bucket)
            .Where(x => ids.Contains(x.Id) && x.Status != FileStatusEnum.Deleted)
            .ToListAsync(cancellationToken);

        foreach (var file in files)
        {
            file.Status = FileStatusEnum.Deleted;
            file.DeletedAt = now;
        }

        return files;
    }

    public async Task DeleteObjectsAsync(IEnumerable<FileObject> files, CancellationToken cancellationToken)
    {
        foreach (var file in files)
        {
            var bucketKey = file.Bucket?.Key ?? FileBucketKeys.Staging;

            await DeleteObjectQuietlyAsync(bucketKey, file.StorageKey, cancellationToken);
        }
    }

    public Task MarkMediaStoreDeletedAsync(Guid mediaStoreId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        return dbContext.FileObjects
            .Where(x => x.MediaStoreId == mediaStoreId && x.Status != FileStatusEnum.Deleted)
            .ExecuteUpdateAsync(x => x
                .SetProperty(f => f.Status, FileStatusEnum.Deleted)
                .SetProperty(f => f.DeletedAt, now), cancellationToken);
    }

    public async Task DeleteMediaStoreObjectsAsync(Guid mediaStoreId, CancellationToken cancellationToken)
    {
        var bucketKeys = await dbContext.FileBuckets.Select(x => x.Key).ToListAsync(cancellationToken);

        foreach (var bucketKey in bucketKeys)
        {
            try
            {
                await fileStorage.DeletePrefixAsync(bucketKey, $"{mediaStoreId}/", cancellationToken);
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Could not delete the files in {Bucket} under {MediaStoreId}.", bucketKey, mediaStoreId);
            }
        }
    }

    public string GetPublicUrl(string bucketKey, string storageKey) => fileStorage.GetPublicUrl(bucketKey, storageKey);

    public string CreateDownloadUrl(string bucketKey, string storageKey, string? fileName) 
        => fileStorage.CreateDownloadUrl(bucketKey, storageKey, fileName);

    private async Task DeleteObjectQuietlyAsync(string bucketKey, string key, CancellationToken cancellationToken)
    {
        try
        {
            await fileStorage.DeleteObjectAsync(bucketKey, key, cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Could not delete {Key} from {Bucket}.", key, bucketKey);
        }
    }
}

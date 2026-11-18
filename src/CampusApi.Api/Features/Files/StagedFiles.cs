using CampusApi.Api.Common.Exceptions;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Files;

public interface IStagedFiles
{
    // Moves a finished upload out of staging into the bucket and media store of the feature using it.
    // The caller saves the changes to the returned file together with its own.
    Task<FileObject> PlaceAsync(Guid fileId, Guid userId, string bucketKey, Guid mediaStoreId, CancellationToken cancellationToken);
}

public class StagedFiles(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IFileStorage fileStorage,
    ILogger<StagedFiles> logger
) : IStagedFiles
{
    public async Task<FileObject> PlaceAsync(Guid fileId, Guid userId, string bucketKey, Guid mediaStoreId, CancellationToken cancellationToken)
    {
        var file = await dbContext.FileObjects
            .SingleOrDefaultAsync(x => x.Id == fileId && x.CreatedByUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(file, nameof(FileObject), fileId);

        if (file.BucketId is not null || file.Status == FileStatus.Deleted)
        {
            throw new BadRequestException("This file was already used. Upload it again.");
        }

        if (file.Status != FileStatus.Ready)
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
            file.Status = FileStatus.Deleted;
            file.DeletedOn = timeProvider.GetUtcNow();

            await dbContext.SaveChangesAsync(cancellationToken);
            await DeleteQuietlyAsync(bucket.Key, key, cancellationToken);
            await DeleteQuietlyAsync(FileBucketKeys.Staging, stagedKey, cancellationToken);

            throw new BadRequestException("The uploaded file does not match the allowed size or type.");
        }

        await DeleteQuietlyAsync(FileBucketKeys.Staging, stagedKey, cancellationToken);

        file.BucketId = bucket.Id;
        file.Bucket = bucket;
        file.MediaStoreId = mediaStoreId;
        file.StorageKey = key;
        file.SizeBytes = info.SizeBytes;

        return file;
    }

    private async Task DeleteQuietlyAsync(string bucketKey, string key, CancellationToken cancellationToken)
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

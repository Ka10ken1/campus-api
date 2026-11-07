using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.FileStorage;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Files.CompleteFileUpload;

public class CompleteFileUploadHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage
) : ICommandHandler<CompleteFileUploadCommand, FileResponse>
{
    public async Task<FileResponse> Handle(CompleteFileUploadCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var file = await dbContext.FileObjects
            .Include(x => x.Bucket)
            .SingleOrDefaultAsync(x => x.Id == command.FileId && x.CreatedByUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(file, nameof(FileObject), command.FileId);

        var bucket = file.Bucket!;

        if (file.Status == FileStatus.Ready)
        {
            return ToResponse(file, bucket);
        }

        if (file.Status != FileStatus.Pending)
        {
            throw new ConflictException("This upload is no longer available.");
        }

        var stagingKey = FileBucketKeys.Staging(file.StorageKey);

        var staged = await fileStorage.GetObjectInfoAsync(bucket.Key, stagingKey, cancellationToken);

        if (staged is null)
        {
            throw new BadRequestException("The file has not been uploaded.");
        }

        if (staged.SizeBytes < 1 || staged.SizeBytes > bucket.MaxSizeBytes)
        {
            await RejectAsync(file, bucket, stagingKey, now, cancellationToken);
        }

        // The upload URL can still write to the staging key, so only the copy is trusted and validated.
        await fileStorage.CopyObjectAsync(bucket.Key, stagingKey, file.StorageKey, cancellationToken);
        await fileStorage.DeleteObjectAsync(bucket.Key, stagingKey, cancellationToken);

        var info = await fileStorage.GetObjectInfoAsync(bucket.Key, file.StorageKey, cancellationToken);
        var head = await fileStorage.ReadHeadAsync(bucket.Key, file.StorageKey, FileSignatures.HeaderLength, cancellationToken);

        if (info is null
            || head is null
            || info.SizeBytes < 1
            || info.SizeBytes > bucket.MaxSizeBytes
            || info.ContentType != file.ContentType
            || !FileSignatures.Matches(file.ContentType, head))
        {
            await RejectAsync(file, bucket, stagingKey, now, cancellationToken);
        }

        file.SizeBytes = info!.SizeBytes;
        file.Status = FileStatus.Ready;
        file.CompletedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(file, bucket);
    }

    private async Task RejectAsync(FileObject file, FileBucket bucket, string stagingKey, DateTimeOffset now, CancellationToken cancellationToken)
    {
        file.Status = FileStatus.Deleted;
        file.DeletedOn = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        await fileStorage.DeleteObjectAsync(bucket.Key, stagingKey, cancellationToken);
        await fileStorage.DeleteObjectAsync(bucket.Key, file.StorageKey, cancellationToken);

        throw new BadRequestException("The uploaded file does not match the allowed size or type.");
    }

    private FileResponse ToResponse(FileObject file, FileBucket bucket)
    {
        return new FileResponse
        {
            Id = file.Id,
            Url = bucket.IsPublic ? fileStorage.GetPublicUrl(bucket.Key, file.StorageKey) : null,
            ContentType = file.ContentType,
            SizeBytes = file.SizeBytes,
            Status = file.Status
        };
    }
}

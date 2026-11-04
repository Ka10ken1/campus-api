using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.FileStorage;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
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

        var info = await fileStorage.GetObjectInfoAsync(bucket.Key, file.StorageKey, cancellationToken);

        if (info is null)
        {
            throw new BadRequestException("The file has not been uploaded.");
        }

        if (info.SizeBytes < 1 || info.SizeBytes > bucket.MaxSizeBytes || info.ContentType != file.ContentType)
        {
            file.Status = FileStatus.Deleted;
            file.DeletedOn = now;

            await dbContext.SaveChangesAsync(cancellationToken);
            await fileStorage.DeleteObjectAsync(bucket.Key, file.StorageKey, cancellationToken);

            throw new BadRequestException("The uploaded file does not match the allowed size or type.");
        }

        file.SizeBytes = info.SizeBytes;
        file.Status = FileStatus.Ready;
        file.CompletedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(file, bucket);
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

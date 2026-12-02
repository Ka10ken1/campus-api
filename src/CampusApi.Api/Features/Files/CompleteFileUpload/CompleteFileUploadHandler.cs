using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums.Files;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Files.Shared;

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
            .SingleOrDefaultAsync(x => x.Id == command.FileId && x.CreatedByUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(file, nameof(FileObject), command.FileId);

        if (file.Status == FileStatusEnum.Ready)
        {
            return ToResponse(file);
        }

        if (file.Status != FileStatusEnum.Pending)
        {
            throw new ConflictException("This upload is no longer available.");
        }

        var staged = await fileStorage.GetObjectInfoAsync(FileBucketKeys.Staging, file.StorageKey, cancellationToken);

        if (staged is null)
        {
            throw new BadRequestException("The file has not been uploaded.");
        }

        var maxSizeBytes = await dbContext.FileBuckets
            .Where(x => x.AllowedContentTypes.Contains(file.ContentType))
            .MaxAsync(x => (long?)x.MaxSizeBytes, cancellationToken) ?? 0;

        var head = await fileStorage.ReadHeadAsync(FileBucketKeys.Staging, file.StorageKey, FileSignatures.HeaderLength, cancellationToken);

        if (staged.SizeBytes < 1
            || staged.SizeBytes != file.SizeBytes
            || staged.SizeBytes > maxSizeBytes
            || staged.ContentType != file.ContentType
            || head is null
            || !FileSignatures.Matches(file.ContentType, head))
        {
            file.Status = FileStatusEnum.Deleted;
            file.DeletedOn = now;

            await dbContext.SaveChangesAsync(cancellationToken);
            await fileStorage.DeleteObjectAsync(FileBucketKeys.Staging, file.StorageKey, cancellationToken);

            throw new BadRequestException("The uploaded file does not match the allowed size or type.");
        }

        file.SizeBytes = staged.SizeBytes;
        file.Status = FileStatusEnum.Ready;
        file.CompletedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(file);
    }

    private static FileResponse ToResponse(FileObject file)
    {
        return new FileResponse
        {
            Id = file.Id,
            ContentType = file.ContentType,
            SizeBytes = file.SizeBytes,
            Status = file.Status
        };
    }
}

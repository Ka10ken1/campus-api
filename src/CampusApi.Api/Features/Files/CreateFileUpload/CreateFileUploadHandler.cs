using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.FileStorage;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusApi.Api.Features.Files.CreateFileUpload;

public class CreateFileUploadHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    IOptions<FileStorageOptions> options
) : ICommandHandler<CreateFileUploadCommand, FileUploadResponse>
{
    private const int FileNameMaxLength = 255;

    private static readonly Dictionary<string, string> Extensions = new()
    {
        ["image/jpeg"] = "jpg",
        ["image/png"] = "png",
        ["image/webp"] = "webp",
        ["application/pdf"] = "pdf"
    };

    public async Task<FileUploadResponse> Handle(CreateFileUploadCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var bucket = await dbContext.FileBuckets.SingleOrDefaultAsync(x => x.Key == command.Bucket, cancellationToken);

        if (bucket is null)
        {
            throw new BadRequestException("Unknown bucket.");
        }

        var contentType = command.ContentType.Trim().ToLowerInvariant();

        if (!bucket.AllowedContentTypes.Contains(contentType))
        {
            throw new BadRequestException($"Files of type '{contentType}' are not allowed here.");
        }

        if (command.SizeBytes < 1 || command.SizeBytes > bucket.MaxSizeBytes)
        {
            throw new BadRequestException($"File size must be between 1 byte and {bucket.MaxSizeBytes} bytes.");
        }

        var ownMediaStoreId = await dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => (Guid?)x.MediaStoreId)
            .SingleOrDefaultAsync(cancellationToken);

        if (ownMediaStoreId is null)
        {
            EntityNotFoundException.Throw(nameof(User), userId);
        }

        var mediaStoreId = command.MediaStoreId ?? ownMediaStoreId.Value;

        if (mediaStoreId != ownMediaStoreId)
        {
            var usedByOthers = await dbContext.FileObjects.AnyAsync(x => x.MediaStoreId == mediaStoreId && x.CreatedByUserId != userId, cancellationToken)
                || await dbContext.Users.IgnoreQueryFilters().AnyAsync(x => x.MediaStoreId == mediaStoreId && x.Id != userId, cancellationToken);

            if (usedByOthers)
            {
                throw new ForbiddenException("This media store belongs to someone else.");
            }
        }

        var fileId = Guid.NewGuid();
        var extension = Extensions.GetValueOrDefault(contentType, "bin");

        dbContext.FileObjects.Add(new FileObject
        {
            Id = fileId,
            CreatedByUserId = userId,
            BucketId = bucket.Id,
            MediaStoreId = mediaStoreId,
            StorageKey = $"{mediaStoreId}/{fileId}.{extension}",
            OriginalFileName = NormalizeFileName(command.FileName),
            ContentType = contentType,
            SizeBytes = command.SizeBytes,
            Status = FileStatus.Pending,
            CreatedOn = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new FileUploadResponse
        {
            FileId = fileId,
            MediaStoreId = mediaStoreId,
            UploadUrl = fileStorage.CreateUploadUrl(bucket.Key, FileBucketKeys.Staging($"{mediaStoreId}/{fileId}.{extension}"), contentType),
            ContentType = contentType,
            ExpiresAt = now.AddMinutes(options.Value.UploadUrlLifetimeMinutes)
        };
    }

    private static string? NormalizeFileName(string? value)
    {
        var name = Path.GetFileName(value?.Trim());

        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return name.Length > FileNameMaxLength ? name[..FileNameMaxLength] : name;
    }
}

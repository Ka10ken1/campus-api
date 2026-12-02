using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Files;
using CampusApi.Storage;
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

        var buckets = await dbContext.FileBuckets
            .Select(x => new { x.AllowedContentTypes, x.MaxSizeBytes })
            .ToListAsync(cancellationToken);

        var contentType = command.ContentType.Trim().ToLowerInvariant();

        if (!buckets.Any(x => x.AllowedContentTypes.Contains(contentType)))
        {
            throw new BadRequestException($"Files of type '{contentType}' are not allowed.");
        }

        var maxSizeBytes = buckets.Where(x => x.AllowedContentTypes.Contains(contentType)).Max(x => x.MaxSizeBytes);

        if (command.SizeBytes < 1 || command.SizeBytes > maxSizeBytes)
        {
            throw new BadRequestException($"File size must be between 1 byte and {maxSizeBytes} bytes.");
        }

        var mediaStoreId = await dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => (Guid?)x.MediaStoreId)
            .SingleOrDefaultAsync(cancellationToken);

        if (mediaStoreId is null)
        {
            EntityNotFoundException.Throw(nameof(User), userId);
        }

        var fileId = Guid.NewGuid();
        var extension = Extensions.GetValueOrDefault(contentType, "bin");

        dbContext.FileObjects.Add(new FileObject
        {
            Id = fileId,
            CreatedByUserId = userId,
            MediaStoreId = mediaStoreId.Value,
            StorageKey = $"{mediaStoreId}/{fileId}.{extension}",
            OriginalFileName = NormalizeFileName(command.FileName),
            ContentType = contentType,
            SizeBytes = command.SizeBytes,
            Status = FileStatusEnum.Pending,
            CreatedOn = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new FileUploadResponse
        {
            FileId = fileId,
            UploadUrl = fileStorage.CreateUploadUrl(FileBucketKeys.Staging, $"{mediaStoreId}/{fileId}.{extension}", contentType, command.SizeBytes),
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

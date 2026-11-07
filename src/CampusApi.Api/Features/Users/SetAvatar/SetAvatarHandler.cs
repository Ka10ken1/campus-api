using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.FileStorage;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.SetAvatar;

public class SetAvatarHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    ILogger<SetAvatarHandler> logger
) : ICommandHandler<SetAvatarCommand, Unit>
{
    public async Task<Unit> Handle(SetAvatarCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var file = await dbContext.FileObjects
            .Include(x => x.Bucket)
            .SingleOrDefaultAsync(x => x.Id == command.FileId && x.CreatedByUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(file, nameof(FileObject), command.FileId);

        if (file.Bucket!.Key != FileBucketKeys.Avatars || file.Status != FileStatus.Ready)
        {
            throw new BadRequestException("The file is not a ready avatar image.");
        }

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        var previous = user.AvatarFileId is null || user.AvatarFileId == file.Id
            ? null
            : await dbContext.FileObjects
                .Include(x => x.Bucket)
                .SingleOrDefaultAsync(x => x.Id == user.AvatarFileId, cancellationToken);

        user.AvatarFileId = file.Id;
        user.AvatarUrl = fileStorage.GetPublicUrl(file.Bucket.Key, file.StorageKey);

        if (previous is not null)
        {
            previous.Status = FileStatus.Deleted;
            previous.DeletedOn = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (previous is not null)
        {
            try
            {
                await fileStorage.DeleteObjectAsync(previous.Bucket!.Key, previous.StorageKey, cancellationToken);
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Could not delete the previous avatar object {StorageKey}.", previous.StorageKey);
            }
        }

        return Unit.Value;
    }
}

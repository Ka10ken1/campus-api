using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Files;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.SetAvatar;

public class SetAvatarHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    IStagedFiles stagedFiles,
    ILogger<SetAvatarHandler> logger
) : ICommandHandler<SetAvatarCommand, Unit>
{
    public async Task<Unit> Handle(SetAvatarCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        if (user.AvatarFileId == command.FileId)
        {
            return Unit.Value;
        }

        var file = await stagedFiles.PlaceAsync(command.FileId, userId, FileBucketKeys.Avatars, user.MediaStoreId, cancellationToken);

        var previous = user.AvatarFileId is null
            ? null
            : await dbContext.FileObjects
                .Include(x => x.Bucket)
                .SingleOrDefaultAsync(x => x.Id == user.AvatarFileId, cancellationToken);

        user.AvatarFileId = file.Id;
        user.AvatarUrl = fileStorage.GetPublicUrl(file.Bucket!.Key, file.StorageKey);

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

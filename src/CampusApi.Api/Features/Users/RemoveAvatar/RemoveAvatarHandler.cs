using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.FileStorage;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Users.RemoveAvatar;

public class RemoveAvatarHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    ILogger<RemoveAvatarHandler> logger
) : ICommandHandler<RemoveAvatarCommand, Unit>
{
    public async Task<Unit> Handle(RemoveAvatarCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        var file = user.AvatarFileId is null
            ? null
            : await dbContext.FileObjects
                .Include(x => x.Bucket)
                .SingleOrDefaultAsync(x => x.Id == user.AvatarFileId, cancellationToken);

        user.AvatarFileId = null;
        user.AvatarUrl = null;

        if (file is not null)
        {
            file.Status = FileStatus.Deleted;
            file.DeletedOn = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (file is not null)
        {
            try
            {
                await fileStorage.DeleteObjectAsync(file.Bucket!.Key, file.StorageKey, cancellationToken);
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Could not delete the avatar object {StorageKey}.", file.StorageKey);
            }
        }

        return Unit.Value;
    }
}

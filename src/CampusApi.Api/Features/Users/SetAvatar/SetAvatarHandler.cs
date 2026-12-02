using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Users.SetAvatar;

public class SetAvatarHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IFileService fileService
) : ICommandHandler<SetAvatarCommand, Unit>
{
    public async Task<Unit> Handle(SetAvatarCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        if (user.AvatarFileId == command.FileId)
        {
            return Unit.Value;
        }

        var file = await fileService.PlaceAsync(command.FileId, userId, FileBucketKeys.Avatars, user.MediaStoreId, cancellationToken);

        var previous = await fileService.MarkDeletedAsync(user.AvatarFileId is { } previousId ? [previousId] : [], cancellationToken);

        user.AvatarFileId = file.Id;
        user.AvatarUrl = fileService.GetPublicUrl(file.Bucket!.Key, file.StorageKey);

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(previous, cancellationToken);

        return Unit.Value;
    }
}

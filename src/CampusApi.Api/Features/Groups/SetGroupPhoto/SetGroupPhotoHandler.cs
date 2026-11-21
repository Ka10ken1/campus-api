using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Api.Features.Files;
using CampusApi.Data;
using CampusApi.Storage;
using MediatR;

namespace CampusApi.Api.Features.Groups.SetGroupPhoto;

public class SetGroupPhotoHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IGroupAccess groupAccess,
    IFileService fileService,
    IChatNotifier chatNotifier
) : ICommandHandler<SetGroupPhotoCommand, Unit>
{
    public async Task<Unit> Handle(SetGroupPhotoCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var membership = await groupAccess.GetAsOwnerAsync(command.GroupId, userId, cancellationToken);

        var group = membership.Group;

        if (group.PhotoFileId == command.FileId)
        {
            return Unit.Value;
        }

        var file = await fileService.PlaceAsync(command.FileId, userId, FileBucketKeys.Avatars, group.MediaStoreId, cancellationToken);

        var previous = await fileService.MarkDeletedAsync(group.PhotoFileId is { } previousId ? [previousId] : [], cancellationToken);

        group.PhotoFileId = file.Id;
        group.PhotoUrl = fileService.GetPublicUrl(file.Bucket!.Key, file.StorageKey);

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(previous, cancellationToken);

        await chatNotifier.GroupChangedAsync(membership.MemberIds, command.GroupId);

        return Unit.Value;
    }
}

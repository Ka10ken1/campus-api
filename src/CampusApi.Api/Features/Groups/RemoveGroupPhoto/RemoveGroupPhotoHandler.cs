using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using MediatR;
using CampusApi.Api.Features.Groups.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Groups.RemoveGroupPhoto;

public class RemoveGroupPhotoHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IGroupAccess groupAccess,
    IFileService fileService,
    IChatNotifier chatNotifier
) : ICommandHandler<RemoveGroupPhotoCommand, Unit>
{
    public async Task<Unit> Handle(RemoveGroupPhotoCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var membership = await groupAccess.GetAsOwnerAsync(command.GroupId, userId, cancellationToken);

        var group = membership.Group;

        if (group.PhotoFileId is null)
        {
            return Unit.Value;
        }

        var files = await fileService.MarkDeletedAsync([group.PhotoFileId.Value], cancellationToken);

        group.PhotoFileId = null;
        group.PhotoUrl = null;

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(files, cancellationToken);

        await chatNotifier.GroupChangedAsync(membership.MemberIds, command.GroupId);

        return Unit.Value;
    }
}

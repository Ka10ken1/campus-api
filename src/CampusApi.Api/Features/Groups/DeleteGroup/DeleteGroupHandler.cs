using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Groups.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Groups.DeleteGroup;

public class DeleteGroupHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IGroupAccess groupAccess,
    IFileService fileService,
    IChatNotifier chatNotifier
) : ICommandHandler<DeleteGroupCommand, Unit>
{
    public async Task<Unit> Handle(DeleteGroupCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var membership = await groupAccess.GetAsOwnerAsync(command.GroupId, userId, cancellationToken);

        var mediaStoreId = membership.Group.MediaStoreId;

        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            dbContext.Conversations.Remove(membership.Group);

            await dbContext.SaveChangesAsync(cancellationToken);

            await fileService.MarkMediaStoreDeletedAsync(mediaStoreId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        await fileService.DeleteMediaStoreObjectsAsync(mediaStoreId, cancellationToken);

        await chatNotifier.GroupChangedAsync(membership.MemberIds, command.GroupId);

        return Unit.Value;
    }
}

using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.DeleteGroup;

public class DeleteGroupHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    IChatNotifier chatNotifier,
    ILogger<DeleteGroupHandler> logger
) : ICommandHandler<DeleteGroupCommand, Unit>
{
    public async Task<Unit> Handle(DeleteGroupCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var participants = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .Where(x => x.ConversationId == command.GroupId && x.Conversation!.Type == ConversationType.Group)
            .ToListAsync(cancellationToken);

        var me = participants.FirstOrDefault(x => x.UserId == userId);

        EntityNotFoundException.ThrowIfNull(me, nameof(Conversation), command.GroupId);

        if (me.Role != ParticipantRole.Owner)
        {
            throw new ForbiddenException("Only the group owner can do this.");
        }

        var mediaStoreId = me.Conversation!.MediaStoreId;
        var now = timeProvider.GetUtcNow();

        var bucketKeys = await dbContext.FileBuckets.Select(x => x.Key).ToListAsync(cancellationToken);

        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            dbContext.Conversations.Remove(me.Conversation);

            await dbContext.SaveChangesAsync(cancellationToken);

            await dbContext.FileObjects
                .Where(x => x.MediaStoreId == mediaStoreId && x.Status != FileStatus.Deleted)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(f => f.Status, FileStatus.Deleted)
                    .SetProperty(f => f.DeletedOn, now), cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        foreach (var bucketKey in bucketKeys)
        {
            try
            {
                await fileStorage.DeletePrefixAsync(bucketKey, $"{mediaStoreId}/", cancellationToken);
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Could not delete the group's files in {Bucket} under {MediaStoreId}.", bucketKey, mediaStoreId);
            }
        }

        await chatNotifier.GroupChangedAsync(participants.Select(x => x.UserId), command.GroupId);

        return Unit.Value;
    }
}

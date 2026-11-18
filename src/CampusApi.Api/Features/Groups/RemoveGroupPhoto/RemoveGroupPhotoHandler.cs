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

namespace CampusApi.Api.Features.Groups.RemoveGroupPhoto;

public class RemoveGroupPhotoHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    IChatNotifier chatNotifier,
    ILogger<RemoveGroupPhotoHandler> logger
) : ICommandHandler<RemoveGroupPhotoCommand, Unit>
{
    public async Task<Unit> Handle(RemoveGroupPhotoCommand command, CancellationToken cancellationToken)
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

        var group = me.Conversation!;

        if (group.PhotoFileId is null)
        {
            return Unit.Value;
        }

        var file = await dbContext.FileObjects
            .Include(x => x.Bucket)
            .SingleOrDefaultAsync(x => x.Id == group.PhotoFileId, cancellationToken);

        group.PhotoFileId = null;
        group.PhotoUrl = null;

        if (file is not null)
        {
            file.Status = FileStatus.Deleted;
            file.DeletedOn = timeProvider.GetUtcNow();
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
                logger.LogWarning(e, "Could not delete the group photo object {StorageKey}.", file.StorageKey);
            }
        }

        await chatNotifier.GroupChangedAsync(participants.Select(x => x.UserId), command.GroupId);

        return Unit.Value;
    }
}

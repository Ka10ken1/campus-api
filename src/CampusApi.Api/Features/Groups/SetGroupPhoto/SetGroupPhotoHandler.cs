using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Api.Features.Files;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.SetGroupPhoto;

public class SetGroupPhotoHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileStorage fileStorage,
    IStagedFiles stagedFiles,
    IChatNotifier chatNotifier,
    ILogger<SetGroupPhotoHandler> logger
) : ICommandHandler<SetGroupPhotoCommand, Unit>
{
    public async Task<Unit> Handle(SetGroupPhotoCommand command, CancellationToken cancellationToken)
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

        if (group.PhotoFileId == command.FileId)
        {
            return Unit.Value;
        }

        var file = await stagedFiles.PlaceAsync(command.FileId, userId, FileBucketKeys.Avatars, group.MediaStoreId, cancellationToken);

        var previous = group.PhotoFileId is null
            ? null
            : await dbContext.FileObjects
                .Include(x => x.Bucket)
                .SingleOrDefaultAsync(x => x.Id == group.PhotoFileId, cancellationToken);

        group.PhotoFileId = file.Id;
        group.PhotoUrl = fileStorage.GetPublicUrl(file.Bucket!.Key, file.StorageKey);

        if (previous is not null)
        {
            previous.Status = FileStatus.Deleted;
            previous.DeletedOn = timeProvider.GetUtcNow();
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
                logger.LogWarning(e, "Could not delete the previous group photo object {StorageKey}.", previous.StorageKey);
            }
        }

        await chatNotifier.GroupChangedAsync(participants.Select(x => x.UserId), command.GroupId);

        return Unit.Value;
    }
}

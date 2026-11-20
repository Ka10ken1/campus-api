using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.DeleteMessage;

public class DeleteMessageHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier,
    IFileStorage fileStorage,
    ILogger<DeleteMessageHandler> logger
) : ICommandHandler<DeleteMessageCommand, MessageResponse>
{
    public async Task<MessageResponse> Handle(DeleteMessageCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var message = await dbContext.Messages
            .SingleOrDefaultAsync(x => x.Id == command.MessageId
                && x.ConversationId == command.ConversationId
                && x.Conversation!.Participants.Any(p => p.UserId == userId), cancellationToken);

        EntityNotFoundException.ThrowIfNull(message, nameof(Message), command.MessageId);

        if (message.SenderUserId != userId)
        {
            throw new ForbiddenException("You can only delete your own messages.");
        }

        FileObject? attachment = null;

        if (message.DeletedAt is null)
        {
            var now = timeProvider.GetUtcNow();

            message.DeletedAt = now;
            message.Body = string.Empty;

            if (message.AttachmentFileId is { } attachmentFileId)
            {
                attachment = await dbContext.FileObjects
                    .Include(x => x.Bucket)
                    .SingleOrDefaultAsync(x => x.Id == attachmentFileId, cancellationToken);

                message.AttachmentFileId = null;

                if (attachment is not null)
                {
                    attachment.Status = FileStatus.Deleted;
                    attachment.DeletedOn = now;
                }
            }

            var reactions = await dbContext.MessageReactions
                .Where(x => x.MessageId == message.Id)
                .ToListAsync(cancellationToken);

            dbContext.MessageReactions.RemoveRange(reactions);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (attachment is not null)
        {
            try
            {
                await fileStorage.DeleteObjectAsync(attachment.Bucket!.Key, attachment.StorageKey, cancellationToken);
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Could not delete the attachment object {StorageKey}.", attachment.StorageKey);
            }
        }

        var response = await dbContext.Messages
            .Where(x => x.Id == message.Id)
            .Select(x => new MessageResponse
            {
                Id = x.Id,
                ConversationId = x.ConversationId,
                SenderId = x.SenderUserId,
                Body = x.Body,
                CreatedAt = x.CreatedAt,
                EditedAt = x.EditedAt,
                IsDeleted = x.DeletedAt != null,
                Attachment = x.AttachmentFile == null ? null : new MessageAttachmentResponse
                {
                    FileId = x.AttachmentFile.Id,
                    ContentType = x.AttachmentFile.ContentType,
                    FileName = x.AttachmentFile.OriginalFileName,
                    SizeBytes = x.AttachmentFile.SizeBytes,
                    StorageKey = x.AttachmentFile.StorageKey
                },
                ReplyTo = x.ReplyToMessage == null ? null : new MessageReplyResponse
                {
                    Id = x.ReplyToMessage.Id,
                    SenderId = x.ReplyToMessage.SenderUserId,
                    Body = x.ReplyToMessage.Body.Length > MessageLimits.ReplyPreviewLength
                        ? x.ReplyToMessage.Body.Substring(0, MessageLimits.ReplyPreviewLength)
                        : x.ReplyToMessage.Body,
                    IsDeleted = x.ReplyToMessage.DeletedAt != null,
                    AttachmentContentType = x.ReplyToMessage.AttachmentFile == null ? null : x.ReplyToMessage.AttachmentFile.ContentType
                },
                Reactions = x.Reactions
                    .OrderBy(r => r.CreatedAt)
                    .Select(r => new MessageReactionResponse { Reaction = r.ReactionId, UserId = r.UserId })
                    .ToList()
            })
            .SingleAsync(cancellationToken);

        response = response.WithSignedAttachment(fileStorage);

        var participantIds = await dbContext.ConversationParticipants
            .Where(x => x.ConversationId == command.ConversationId)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        await chatNotifier.MessageUpdatedAsync(participantIds, response);

        return response;
    }
}

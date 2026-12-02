using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using CampusApi.Messaging.Contracts;
using CampusApi.Storage;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Conversations.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Conversations.SendMessage;

public class SendMessageHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IMessagingPolicy messagingPolicy,
    IChatNotifier chatNotifier,
    IPublishEndpoint publishEndpoint,
    IFileService fileService
) : ICommandHandler<SendMessageCommand, MessageResponse>
{
    public async Task<MessageResponse> Handle(SendMessageCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var body = MessageRules.NormalizeBody(command.Body, allowEmpty: command.AttachmentFileId is not null);

        var participant = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .SingleOrDefaultAsync(x => x.ConversationId == command.ConversationId && x.UserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(participant, nameof(Conversation), command.ConversationId);

        var recipientIds = await dbContext.ConversationParticipants
            .Where(x => x.ConversationId == command.ConversationId && x.UserId != userId)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        if (participant.Conversation!.Type == ConversationTypeEnum.Direct
            && recipientIds is [var recipientId]
            && !await messagingPolicy.CanMessageAsync(userId, recipientId, cancellationToken))
        {
            throw new ForbiddenException("This user doesn't accept messages from you.");
        }

        MessageReplyResponse? replyTo = null;

        if (command.ReplyToMessageId is { } replyToMessageId)
        {
            replyTo = await dbContext.Messages
                .Where(x => x.Id == replyToMessageId && x.ConversationId == command.ConversationId)
                .Select(x => new MessageReplyResponse
                {
                    Id = x.Id,
                    SenderId = x.SenderUserId,
                    Body = x.Body.Length > MessageLimits.ReplyPreviewLength ? x.Body.Substring(0, MessageLimits.ReplyPreviewLength) : x.Body,
                    IsDeleted = x.DeletedAt != null,
                    AttachmentContentType = x.AttachmentFile == null ? null : x.AttachmentFile.ContentType
                })
                .SingleOrDefaultAsync(cancellationToken);

            EntityNotFoundException.ThrowIfNull(replyTo, nameof(Message), replyToMessageId);

            if (replyTo.IsDeleted)
            {
                throw new BadRequestException("You can't reply to a deleted message.");
            }
        }

        MessageAttachmentResponse? attachment = null;

        if (command.AttachmentFileId is { } attachmentFileId)
        {
            var file = await fileService.PlaceAsync(
                attachmentFileId,
                userId,
                FileBucketKeys.ChatFiles,
                participant.Conversation.MediaStoreId,
                cancellationToken);

            attachment = new MessageAttachmentResponse
            {
                FileId = file.Id,
                ContentType = file.ContentType,
                FileName = file.OriginalFileName,
                SizeBytes = file.SizeBytes,
                StorageKey = file.StorageKey
            };
        }

        var now = timeProvider.GetUtcNow();

        var message = new Message
        {
            Id = Guid.CreateVersion7(now),
            ConversationId = command.ConversationId,
            SenderUserId = userId,
            Body = body,
            CreatedAt = now,
            ReplyToMessageId = replyTo?.Id,
            AttachmentFileId = attachment?.FileId
        };

        dbContext.Messages.Add(message);
        participant.Conversation!.LastMessageAt = now;
        participant.LastReadAt = now;

        await publishEndpoint.Publish(new MessageSentMessage
        {
            MessageId = message.Id,
            ConversationId = command.ConversationId,
            SenderId = userId,
            RecipientIds = recipientIds
        }, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new MessageResponse
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderUserId,
            Body = message.Body,
            CreatedAt = message.CreatedAt,
            Attachment = attachment,
            ReplyTo = replyTo
        }.WithSignedAttachment(fileService);

        // The sender is included so their other devices update too.
        await chatNotifier.MessageSentAsync([..recipientIds, userId], response);

        return response;
    }
}

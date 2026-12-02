using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Conversations.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Conversations.EditMessage;

public class EditMessageHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier,
    IFileService fileService
) : ICommandHandler<EditMessageCommand, MessageResponse>
{
    public async Task<MessageResponse> Handle(EditMessageCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var message = await dbContext.Messages
            .SingleOrDefaultAsync(x => x.Id == command.MessageId
                && x.ConversationId == command.ConversationId
                && x.Conversation!.Participants.Any(p => p.UserId == userId), cancellationToken);

        EntityNotFoundException.ThrowIfNull(message, nameof(Message), command.MessageId);

        if (message.SenderUserId != userId)
        {
            throw new ForbiddenException("You can only edit your own messages.");
        }

        if (message.DeletedAt is not null)
        {
            throw new ConflictException("This message was deleted.");
        }

        var body = MessageRules.NormalizeBody(command.Body, allowEmpty: message.AttachmentFileId is not null);

        if (body != message.Body)
        {
            message.Body = body;
            message.EditedAt = timeProvider.GetUtcNow();
        }

        await dbContext.SaveChangesAsync(cancellationToken);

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

        response = response.WithSignedAttachment(fileService);

        var participantIds = await dbContext.ConversationParticipants
            .Where(x => x.ConversationId == command.ConversationId)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        await chatNotifier.MessageUpdatedAsync(participantIds, response);

        return response;
    }
}

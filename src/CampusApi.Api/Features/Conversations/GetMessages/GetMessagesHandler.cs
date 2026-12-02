using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Conversations.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Conversations.GetMessages;

public class GetMessagesHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IFileService fileService
) : IQueryHandler<GetMessagesQuery, MessagesResponse>
{
    private const int MaxLimit = 100;

    public async Task<MessagesResponse> Handle(GetMessagesQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (query.Limit is < 1 or > MaxLimit)
        {
            throw new BadRequestException($"Limit must be between 1 and {MaxLimit}.");
        }

        var isParticipant = await dbContext.ConversationParticipants
            .AnyAsync(x => x.ConversationId == query.ConversationId && x.UserId == userId, cancellationToken);

        if (!isParticipant)
        {
            EntityNotFoundException.Throw(nameof(Conversation), query.ConversationId);
        }

        var messages = dbContext.Messages.Where(x => x.ConversationId == query.ConversationId);

        if (query.Before is not null)
        {
            var before = await dbContext.Messages
                .Where(x => x.Id == query.Before && x.ConversationId == query.ConversationId)
                .Select(x => new { x.Id, x.CreatedAt })
                .SingleOrDefaultAsync(cancellationToken);

            EntityNotFoundException.ThrowIfNull(before, nameof(Message), query.Before);

            messages = messages.Where(x => EF.Functions.LessThan(
                ValueTuple.Create(x.CreatedAt, x.Id),
                ValueTuple.Create(before.CreatedAt, before.Id)));
        }

        var items = await messages
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(query.Limit + 1)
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
            .ToListAsync(cancellationToken);

        return new MessagesResponse
        {
            Items = items.Take(query.Limit).Select(x => x.WithSignedAttachment(fileService)).ToList(),
            HasMore = items.Count > query.Limit
        };
    }
}

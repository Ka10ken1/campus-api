using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.GetConversation;

public class GetConversationHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetConversationQuery, ConversationResponse>
{
    public async Task<ConversationResponse> Handle(GetConversationQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        // Filters are ignored so a chat with a deactivated user still opens, marked as deactivated.
        var conversation = await dbContext.ConversationParticipants
            .IgnoreQueryFilters()
            .Where(x => x.ConversationId == query.ConversationId && x.UserId == userId)
            .Select(x => new ConversationResponse
            {
                Id = x.ConversationId,
                Type = x.Conversation!.Type,
                Name = x.Conversation.Name,
                Description = x.Conversation.Description,
                PhotoUrl = x.Conversation.PhotoUrl,
                MemberCount = x.Conversation.Participants.Count,
                OtherUser = x.Conversation.Participants
                    .Where(p => p.UserId != userId && x.Conversation.Type == ConversationTypeEnum.Direct)
                    .Select(p => new ConversationUserResponse
                    {
                        Id = p.UserId,
                        DisplayName = p.User!.DisplayName,
                        AvatarUrl = p.User.AvatarUrl,
                        IsDeactivated = p.User.StatusId != UserStatusEnum.Active
                    })
                    .FirstOrDefault(),
                LastMessage = x.Conversation.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new MessageResponse
                    {
                        Id = m.Id,
                        ConversationId = m.ConversationId,
                        SenderId = m.SenderUserId,
                        Body = m.Body,
                        CreatedAt = m.CreatedAt,
                        EditedAt = m.EditedAt,
                        IsDeleted = m.DeletedAt != null,
                        Attachment = m.AttachmentFile == null ? null : new MessageAttachmentResponse
                        {
                            FileId = m.AttachmentFile.Id,
                            ContentType = m.AttachmentFile.ContentType,
                            FileName = m.AttachmentFile.OriginalFileName,
                            SizeBytes = m.AttachmentFile.SizeBytes
                        }
                    })
                    .FirstOrDefault(),
                UnreadCount = x.Conversation.Messages
                    .Count(m => m.SenderUserId != userId && (x.LastReadAt == null || m.CreatedAt > x.LastReadAt)),
                CreatedAt = x.Conversation.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(conversation, nameof(Conversation), query.ConversationId);

        return conversation;
    }
}

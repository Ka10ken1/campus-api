using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.GetConversations;

public class GetConversationsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetConversationsQuery, List<ConversationResponse>>
{
    public async Task<List<ConversationResponse>> Handle(GetConversationsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        // Filters are ignored so chats with deactivated users still show, marked as deactivated.
        return await dbContext.ConversationParticipants
            .IgnoreQueryFilters()
            .Where(x => x.UserId == userId
                && (x.Conversation!.LastMessageAt != null || x.Conversation.Type == ConversationTypeEnum.Group))
            .OrderByDescending(x => x.Conversation!.LastMessageAt ?? x.Conversation.CreatedAt)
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
            .ToListAsync(cancellationToken);
    }
}

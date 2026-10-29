using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data;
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
            .Where(x => x.UserId == userId && x.Conversation!.LastMessageAt != null)
            .OrderByDescending(x => x.Conversation!.LastMessageAt)
            .Select(x => new ConversationResponse
            {
                Id = x.ConversationId,
                OtherUser = x.Conversation!.Participants
                    .Where(p => p.UserId != userId)
                    .Select(p => new ConversationUserResponse
                    {
                        Id = p.UserId,
                        DisplayName = p.User!.DisplayName,
                        AvatarUrl = p.User.AvatarUrl,
                        IsDeactivated = p.User.IsDeactivated
                    })
                    .FirstOrDefault()!,
                LastMessage = x.Conversation.Messages
                    .OrderByDescending(m => m.CreatedAt)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new MessageResponse
                    {
                        Id = m.Id,
                        ConversationId = m.ConversationId,
                        SenderId = m.SenderId,
                        Body = m.Body,
                        CreatedAt = m.CreatedAt
                    })
                    .FirstOrDefault(),
                UnreadCount = x.Conversation.Messages
                    .Count(m => m.SenderId != userId && (x.LastReadAt == null || m.CreatedAt > x.LastReadAt)),
                CreatedAt = x.Conversation.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}

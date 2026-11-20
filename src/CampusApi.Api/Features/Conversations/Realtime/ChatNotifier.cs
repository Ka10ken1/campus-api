using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.StudySessions.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace CampusApi.Api.Features.Conversations.Realtime;

public class ChatNotifier(IHubContext<ChatHub, IChatClient> hubContext) : IChatNotifier
{
    public Task MessageSentAsync(IEnumerable<Guid> participantIds, MessageResponse message)
    {
        return hubContext.Clients.Users(ToUserIds(participantIds)).MessageReceived(message);
    }

    public Task MessageUpdatedAsync(IEnumerable<Guid> participantIds, MessageResponse message)
    {
        return hubContext.Clients.Users(ToUserIds(participantIds)).MessageUpdated(message);
    }

    public Task ConversationReadAsync(IEnumerable<Guid> participantIds, ConversationReadEvent readEvent)
    {
        return hubContext.Clients.Users(ToUserIds(participantIds)).ConversationRead(readEvent);
    }

    public Task GroupChangedAsync(IEnumerable<Guid> userIds, Guid conversationId)
    {
        return hubContext.Clients.Users(ToUserIds(userIds)).GroupChanged(conversationId);
    }

    public Task StudySessionInvitedAsync(IEnumerable<Guid> userIds, StudySessionInvitedEvent invitedEvent)
    {
        return hubContext.Clients.Users(ToUserIds(userIds)).StudySessionInvited(invitedEvent);
    }

    public Task ServiceTierChangedAsync(Guid userId)
    {
        return hubContext.Clients.User(userId.ToString()).ServiceTierChanged();
    }

    private static List<string> ToUserIds(IEnumerable<Guid> participantIds) => participantIds.Select(x => x.ToString()).ToList();
}

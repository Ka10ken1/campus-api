using CampusApi.Api.Features.Conversations.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace CampusApi.Api.Features.Conversations.Realtime;

public class ChatNotifier(IHubContext<ChatHub, IChatClient> hubContext) : IChatNotifier
{
    public Task MessageSentAsync(IEnumerable<Guid> participantIds, MessageResponse message)
    {
        return hubContext.Clients.Users(ToUserIds(participantIds)).MessageReceived(message);
    }

    public Task ConversationReadAsync(IEnumerable<Guid> participantIds, ConversationReadEvent readEvent)
    {
        return hubContext.Clients.Users(ToUserIds(participantIds)).ConversationRead(readEvent);
    }

    public Task GroupChangedAsync(IEnumerable<Guid> userIds, Guid conversationId)
    {
        return hubContext.Clients.Users(ToUserIds(userIds)).GroupChanged(conversationId);
    }

    private static List<string> ToUserIds(IEnumerable<Guid> participantIds) => participantIds.Select(x => x.ToString()).ToList();
}

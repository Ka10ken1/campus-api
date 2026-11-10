using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace CampusApi.Api.Features.ConnectionRequests.Realtime;

public class ConnectionNotifier(IHubContext<ChatHub, IChatClient> hubContext) : IConnectionNotifier
{
    public Task RequestReceivedAsync(Guid receiverId, ConnectionRequestEvent requestEvent)
    {
        return hubContext.Clients.User(receiverId.ToString()).ConnectionRequestReceived(requestEvent);
    }

    public Task RequestAcceptedAsync(Guid requesterId, ConnectionRequestEvent requestEvent)
    {
        return hubContext.Clients.User(requesterId.ToString()).ConnectionRequestAccepted(requestEvent);
    }

    public Task ConnectionChangedAsync(Guid recipientId, ConnectionChangedEvent changedEvent)
    {
        return hubContext.Clients.User(recipientId.ToString()).ConnectionChanged(changedEvent);
    }
}

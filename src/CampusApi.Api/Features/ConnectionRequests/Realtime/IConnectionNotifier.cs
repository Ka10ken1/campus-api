using CampusApi.Api.Features.ConnectionRequests.Dtos;

namespace CampusApi.Api.Features.ConnectionRequests.Realtime;

public interface IConnectionNotifier
{
    Task RequestReceivedAsync(Guid receiverId, ConnectionRequestEvent requestEvent);
    Task RequestAcceptedAsync(Guid requesterId, ConnectionRequestEvent requestEvent);
    Task ConnectionChangedAsync(Guid recipientId, ConnectionChangedEvent changedEvent);
}

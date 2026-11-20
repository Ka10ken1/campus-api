using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.Conversations.Realtime;

// Events the server pushes to connected apps.
public interface IChatClient
{
    Task MessageReceived(MessageResponse message);
    Task MessageUpdated(MessageResponse message);
    Task ConversationRead(ConversationReadEvent readEvent);
    Task GroupChanged(Guid conversationId);
    Task ConnectionRequestReceived(ConnectionRequestEvent requestEvent);
    Task ConnectionRequestAccepted(ConnectionRequestEvent requestEvent);
    Task ConnectionChanged(ConnectionChangedEvent changedEvent);
    Task StudySessionInvited(StudySessionInvitedEvent invitedEvent);
    Task ServiceTierChanged();
}

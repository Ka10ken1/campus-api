using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.Conversations.Realtime;

public interface IChatNotifier
{
    Task MessageSentAsync(IEnumerable<Guid> participantIds, MessageResponse message);
    Task MessageUpdatedAsync(IEnumerable<Guid> participantIds, MessageResponse message);
    Task ConversationReadAsync(IEnumerable<Guid> participantIds, ConversationReadEvent readEvent);
    Task GroupChangedAsync(IEnumerable<Guid> userIds, Guid conversationId);
    Task StudySessionInvitedAsync(IEnumerable<Guid> userIds, StudySessionInvitedEvent invitedEvent);
    Task ServiceTierChangedAsync(Guid userId);
}

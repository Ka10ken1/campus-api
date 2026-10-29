using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.Realtime;

// Events the server pushes to connected apps.
public interface IChatClient
{
    Task MessageReceived(MessageResponse message);
    Task ConversationRead(ConversationReadEvent readEvent);
}

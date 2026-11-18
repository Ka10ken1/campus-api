using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.RemoveMessageReaction;

public record RemoveMessageReactionCommand(Guid ConversationId, Guid MessageId) : ICommand<MessageResponse>;

using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Conversations.SetMessageReaction;

public record SetMessageReactionCommand(Guid ConversationId, Guid MessageId, MessageReactionType Reaction) : ICommand<MessageResponse>;

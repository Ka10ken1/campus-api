using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data.Enums.Messaging;

namespace CampusApi.Api.Features.Conversations.SetMessageReaction;

public record SetMessageReactionCommand(Guid ConversationId, Guid MessageId, MessageReactionTypeEnum Reaction) : ICommand<MessageResponse>;

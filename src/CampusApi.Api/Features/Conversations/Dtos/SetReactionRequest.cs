using CampusApi.Data.Enums.Messaging;

namespace CampusApi.Api.Features.Conversations.Dtos;

public record SetReactionRequest(MessageReactionTypeEnum Reaction);

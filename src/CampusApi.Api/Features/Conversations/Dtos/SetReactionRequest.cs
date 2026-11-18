using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Conversations.Dtos;

public record SetReactionRequest(MessageReactionType Reaction);

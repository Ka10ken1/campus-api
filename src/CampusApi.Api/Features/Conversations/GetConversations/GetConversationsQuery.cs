using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.GetConversations;

public record GetConversationsQuery : IQuery<List<ConversationResponse>>;

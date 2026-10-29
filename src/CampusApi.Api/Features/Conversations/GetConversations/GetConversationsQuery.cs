using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.GetConversations;

public record GetConversationsQuery : IQuery<List<ConversationResponse>>;

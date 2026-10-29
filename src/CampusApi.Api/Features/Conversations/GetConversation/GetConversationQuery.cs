using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.GetConversation;

public record GetConversationQuery(Guid ConversationId) : IQuery<ConversationResponse>;

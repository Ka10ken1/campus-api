using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.GetMessages;

public record GetMessagesQuery(Guid ConversationId, Guid? Before, int Limit) : IQuery<MessagesResponse>;

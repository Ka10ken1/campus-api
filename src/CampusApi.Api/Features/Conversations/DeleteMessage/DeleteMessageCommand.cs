using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.DeleteMessage;

public record DeleteMessageCommand(Guid ConversationId, Guid MessageId) : ICommand<MessageResponse>;

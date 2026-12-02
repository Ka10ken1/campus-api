using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.EditMessage;

public record EditMessageCommand(Guid ConversationId, Guid MessageId, string Body) : ICommand<MessageResponse>;

using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Conversations.MarkConversationRead;

public record MarkConversationReadCommand(Guid ConversationId) : ICommand<Unit>;

using CampusApi.Api.Common.Cqrs;

namespace CampusApi.Api.Features.Conversations.StartConversation;

public record StartConversationCommand(Guid UserId) : ICommand<Guid>;

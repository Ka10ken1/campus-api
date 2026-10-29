using CampusApi.Api.Common.Messaging;

namespace CampusApi.Api.Features.Conversations.StartConversation;

public record StartConversationCommand(Guid UserId) : ICommand<Guid>;

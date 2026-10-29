using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.BlockedUsers.UnblockUser;

public record UnblockUserCommand(Guid UserId) : ICommand<Unit>;

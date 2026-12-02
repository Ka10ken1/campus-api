using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.BlockedUsers.UnblockUser;

public record UnblockUserCommand(Guid UserId) : ICommand<Unit>;

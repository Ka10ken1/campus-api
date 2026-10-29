using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.BlockedUsers.BlockUser;

public record BlockUserCommand(Guid UserId) : ICommand<Unit>;

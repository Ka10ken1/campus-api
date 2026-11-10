using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Admin.UnsuspendUser;

public record UnsuspendUserCommand(Guid UserId) : ICommand<Unit>;

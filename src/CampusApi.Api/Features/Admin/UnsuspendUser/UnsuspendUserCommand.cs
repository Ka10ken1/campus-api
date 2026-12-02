using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Admin.UnsuspendUser;

public record UnsuspendUserCommand(Guid UserId) : ICommand<Unit>;

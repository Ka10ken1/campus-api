using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Admin.SuspendUser;

public record SuspendUserCommand(Guid UserId, string? Note) : ICommand<Unit>;

using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Admin.RevokeServiceTierGrant;

public record RevokeServiceTierGrantCommand(Guid UserId, Guid GrantId, string? Note) : ICommand<Unit>;

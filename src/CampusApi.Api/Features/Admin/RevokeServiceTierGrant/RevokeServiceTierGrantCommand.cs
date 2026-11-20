using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Admin.RevokeServiceTierGrant;

public record RevokeServiceTierGrantCommand(Guid UserId, Guid GrantId, string? Note) : ICommand<Unit>;

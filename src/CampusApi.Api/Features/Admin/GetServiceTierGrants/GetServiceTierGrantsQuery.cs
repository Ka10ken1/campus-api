using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Admin.Dtos;

namespace CampusApi.Api.Features.Admin.GetServiceTierGrants;

public record GetServiceTierGrantsQuery(Guid UserId) : IQuery<List<AdminServiceTierGrantResponse>>;

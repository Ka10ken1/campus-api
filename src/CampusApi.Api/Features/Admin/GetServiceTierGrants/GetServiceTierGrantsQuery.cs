using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Admin.Dtos;

namespace CampusApi.Api.Features.Admin.GetServiceTierGrants;

public record GetServiceTierGrantsQuery(Guid UserId) : IQuery<List<AdminServiceTierGrantResponse>>;

using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.ServiceTiers.Dtos;

namespace CampusApi.Api.Features.ServiceTiers.GetServiceTiers;

public record GetServiceTiersQuery : IQuery<List<ServiceTierResponse>>;

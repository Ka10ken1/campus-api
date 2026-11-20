using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.ServiceTiers.Dtos;

namespace CampusApi.Api.Features.ServiceTiers.GetCurrentServiceTier;

public record GetCurrentServiceTierQuery : IQuery<CurrentServiceTierResponse>;

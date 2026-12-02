using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.Admin.Dtos;

public record GrantServiceTierRequest(ServiceTierEnum ServiceTier, DateTimeOffset? EndsAt, string? Note);

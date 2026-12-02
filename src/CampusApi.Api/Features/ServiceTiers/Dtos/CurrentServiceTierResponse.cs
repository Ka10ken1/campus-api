using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.ServiceTiers.Dtos;

public record CurrentServiceTierResponse
{
    public required ServiceTierEnum Id { get; init; }
    public required string Name { get; init; }
    public ServiceTierGrantSourceEnum? Source { get; init; }
    public DateTimeOffset? EndsAt { get; init; }
    public required List<CurrentFeatureLimitResponse> Features { get; init; }
}

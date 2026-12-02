using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.ServiceTiers.Dtos;

public record ServiceTierResponse
{
    public required ServiceTierEnum Id { get; init; }
    public required string Name { get; init; }
    public required List<ServiceTierLimitResponse> Limits { get; init; }
}

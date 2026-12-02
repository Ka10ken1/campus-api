using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.ServiceTiers.Dtos;

public record ServiceTierLimitResponse
{
    public required FeatureEnum Feature { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required FeatureKindEnum Kind { get; init; }
    public required FeaturePeriodEnum Period { get; init; }
    public required bool IsEnabled { get; init; }
    public long? Limit { get; init; }
}

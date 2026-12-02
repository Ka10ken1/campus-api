using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.Admin.Dtos;

public record AdminServiceTierLimitResponse
{
    public required ServiceTierEnum ServiceTier { get; init; }
    public required FeatureEnum Feature { get; init; }
    public required string Name { get; init; }
    public required FeatureKindEnum Kind { get; init; }
    public required FeaturePeriodEnum Period { get; init; }
    public required bool IsEnabled { get; init; }
    public long? Limit { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public AdminUserResponse? UpdatedByUser { get; init; }
}

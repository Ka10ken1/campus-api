using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.ServiceTiers.Limits;

public record FeatureLimit(
    FeatureEnum Feature,
    FeatureKindEnum Kind,
    FeaturePeriodEnum Period,
    bool IsEnabled,
    long? Limit);

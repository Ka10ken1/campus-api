using CampusApi.Data.Enums;

namespace CampusApi.Api.Common.ServiceTiers;

public record FeatureLimit(
    FeatureEnum Feature,
    FeatureKind Kind,
    FeaturePeriod Period,
    bool IsEnabled,
    long? Limit);

using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.ServiceTiers;

public class Feature
{
    public FeatureEnum Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public FeatureKind Kind { get; set; }
    public FeaturePeriod Period { get; set; }
}

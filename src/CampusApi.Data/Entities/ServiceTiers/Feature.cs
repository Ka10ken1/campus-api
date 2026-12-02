using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Data.Entities.ServiceTiers;

public class Feature
{
    public FeatureEnum Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public FeatureKindEnum Kind { get; set; }
    public FeaturePeriodEnum Period { get; set; }
}

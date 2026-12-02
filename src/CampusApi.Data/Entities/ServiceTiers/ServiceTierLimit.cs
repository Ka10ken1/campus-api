using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Data.Entities.ServiceTiers;

public class ServiceTierLimit
{
    public ServiceTierEnum ServiceTierId { get; set; }
    public ServiceTier? ServiceTier { get; set; }

    public FeatureEnum FeatureId { get; set; }
    public Feature? Feature { get; set; }

    public bool IsEnabled { get; set; }
    public long? Limit { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public User? UpdatedByUser { get; set; }
}

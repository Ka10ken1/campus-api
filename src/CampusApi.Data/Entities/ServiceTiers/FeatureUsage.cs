using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Data.Entities.ServiceTiers;

public class FeatureUsage
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public FeatureEnum FeatureId { get; set; }
    public Feature? Feature { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}

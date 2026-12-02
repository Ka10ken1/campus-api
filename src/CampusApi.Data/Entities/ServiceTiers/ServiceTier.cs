using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Data.Entities.ServiceTiers;

public class ServiceTier
{
    public ServiceTierEnum Id { get; set; }
    public required string Name { get; set; }

    public ICollection<ServiceTierLimit> Limits { get; set; } = [];
}

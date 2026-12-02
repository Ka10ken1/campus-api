using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Data.Entities.ServiceTiers;

public class ServiceTierGrant
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public ServiceTierEnum ServiceTierId { get; set; }
    public ServiceTier? ServiceTier { get; set; }

    public ServiceTierGrantSourceEnum Source { get; set; }

    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }

    public Guid? GrantedByUserId { get; set; }
    public User? GrantedByUser { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public Guid? RevokedByUserId { get; set; }
    public User? RevokedByUser { get; set; }

    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

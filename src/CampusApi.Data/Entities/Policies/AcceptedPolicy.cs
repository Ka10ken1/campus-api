using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Policies;

public class AcceptedPolicy
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid PolicyId { get; set; }
    public Policy? Policy { get; set; }

    public DateTimeOffset AcceptedAt { get; set; }
}

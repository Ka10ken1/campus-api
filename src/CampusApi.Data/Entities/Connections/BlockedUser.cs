using CampusApi.Data.Entities.Users;

namespace CampusApi.Data.Entities.Connections;

public class BlockedUser
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid BlockedUserId { get; set; }
    public User? Blocked { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

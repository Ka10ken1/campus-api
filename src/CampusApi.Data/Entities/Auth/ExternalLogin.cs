using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Auth;

namespace CampusApi.Data.Entities.Auth;

public class ExternalLogin
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public AuthProviderEnum Provider { get; set; }

    public required string Subject { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastLoginAt { get; set; }
}

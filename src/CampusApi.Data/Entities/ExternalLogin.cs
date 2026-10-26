using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities;

public class ExternalLogin
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public AuthProvider Provider { get; set; }

    public required string Subject { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastLoginAt { get; set; }
}

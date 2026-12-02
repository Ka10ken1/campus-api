using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Notifications;

namespace CampusApi.Data.Entities.Notifications;

public class DeviceToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public required string Token { get; set; }
    public string? InstallationId { get; set; }
    public DevicePlatformEnum Platform { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

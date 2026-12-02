using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Connections;

namespace CampusApi.Data.Entities.Connections;

public class ConnectionRequest
{
    public Guid Id { get; set; }

    public Guid RequesterUserId { get; set; }
    public User? RequesterUser { get; set; }

    public Guid ReceiverUserId { get; set; }
    public User? ReceiverUser { get; set; }

    public ConnectionRequestStatusEnum Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
}

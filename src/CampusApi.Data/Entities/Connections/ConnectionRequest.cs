using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.Connections;

public class ConnectionRequest
{
    public Guid Id { get; set; }

    public Guid RequesterId { get; set; }
    public User? Requester { get; set; }

    public Guid ReceiverId { get; set; }
    public User? Receiver { get; set; }

    public ConnectionRequestStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
}

namespace CampusApi.Messaging.Events;

public record ConnectionRequestAccepted
{
    public required Guid RequesterId { get; init; }
    public required Guid AccepterId { get; init; }
}

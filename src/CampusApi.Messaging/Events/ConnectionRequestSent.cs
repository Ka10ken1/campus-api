namespace CampusApi.Messaging.Events;

public record ConnectionRequestSent
{
    public required Guid RequesterId { get; init; }
    public required Guid ReceiverId { get; init; }
}

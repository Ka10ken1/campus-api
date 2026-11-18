namespace CampusApi.Messaging.Contracts;

public record ConnectionRequestAcceptedMessage
{
    public required Guid RequesterId { get; init; }
    public required Guid AccepterId { get; init; }
}

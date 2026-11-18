namespace CampusApi.Messaging.Contracts;

public record ConnectionRequestSentMessage
{
    public required Guid RequesterId { get; init; }
    public required Guid ReceiverId { get; init; }
}

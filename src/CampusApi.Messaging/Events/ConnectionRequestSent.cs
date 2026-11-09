namespace CampusApi.Messaging.Events;

public record ConnectionRequestSent : IIntegrationEvent
{
    public static string RoutingKey => EventRoutingKeys.ConnectionRequestSent;

    public required Guid RequesterId { get; init; }
    public required Guid ReceiverId { get; init; }
}

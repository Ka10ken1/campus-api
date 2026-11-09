namespace CampusApi.Messaging.Events;

public record ConnectionRequestAccepted : IIntegrationEvent
{
    public static string RoutingKey => EventRoutingKeys.ConnectionRequestAccepted;

    public required Guid RequesterId { get; init; }
    public required Guid AccepterId { get; init; }
}

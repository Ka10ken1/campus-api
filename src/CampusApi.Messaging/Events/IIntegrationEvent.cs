namespace CampusApi.Messaging.Events;

public interface IIntegrationEvent
{
    static abstract string RoutingKey { get; }
}

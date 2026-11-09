using CampusApi.Messaging.Events;

namespace CampusApi.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event) where TEvent : IIntegrationEvent;
}

using CampusApi.Messaging.Events;

namespace CampusApi.Messaging;

public class NoOpEventPublisher : IEventPublisher
{
    public Task PublishAsync<TEvent>(TEvent @event) where TEvent : IIntegrationEvent => Task.CompletedTask;
}

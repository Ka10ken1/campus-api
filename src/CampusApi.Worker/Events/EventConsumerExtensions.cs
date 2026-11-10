using CampusApi.Messaging;
using MassTransit;

namespace CampusApi.Worker.Events;

public static class EventConsumerExtensions
{
    public static void AddEventConsumer<TEvent, TConsumer>(this IBusRegistrationConfigurator bus)
        where TEvent : class
        where TConsumer : class, IEventConsumer<TEvent>
    {
        bus.AddConsumer<EnqueueJobConsumer<TEvent, TConsumer>>()
            .Endpoint(endpoint => endpoint.Name = KebabCaseEndpointNameFormatter.Instance.SanitizeName(typeof(TConsumer).Name));
    }
}

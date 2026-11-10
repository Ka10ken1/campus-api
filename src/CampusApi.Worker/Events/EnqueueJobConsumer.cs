using CampusApi.Messaging;
using Hangfire;
using MassTransit;

namespace CampusApi.Worker.Events;

public class EnqueueJobConsumer<TEvent, TConsumer>(IBackgroundJobClient jobs) : IConsumer<TEvent>
    where TEvent : class
    where TConsumer : class, IEventConsumer<TEvent>
{
    public Task Consume(ConsumeContext<TEvent> context)
    {
        var message = context.Message;

        jobs.Enqueue<TConsumer>(x => x.ConsumeAsync(message, CancellationToken.None));

        return Task.CompletedTask;
    }
}

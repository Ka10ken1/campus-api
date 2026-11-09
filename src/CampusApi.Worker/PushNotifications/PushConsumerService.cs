using System.Text;
using CampusApi.Messaging;
using Hangfire;

namespace CampusApi.Worker.PushNotifications;

public class PushConsumerService(
    QueueConsumer consumer,
    IBackgroundJobClient jobs
) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return consumer.RunAsync(MessagingTopology.PushQueue, EnqueueAsync, stoppingToken);
    }

    private Task EnqueueAsync(string routingKey, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        var payload = Encoding.UTF8.GetString(body.Span);

        jobs.Enqueue<PushNotificationJob>(x => x.HandleAsync(routingKey, payload, CancellationToken.None));

        return Task.CompletedTask;
    }
}

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace CampusApi.Messaging;

public class QueueConsumer(
    IOptions<RabbitMqOptions> options,
    ILogger<QueueConsumer> logger
)
{
    private const int MaxAttempts = 3;
    private const ushort Prefetch = 10;
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    public async Task RunAsync(string queue, Func<string, ReadOnlyMemory<byte>, CancellationToken, Task> handle, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(queue, handle, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                logger.LogError(e, "Lost the connection to RabbitMQ, retrying in {Seconds}s.", ReconnectDelay.TotalSeconds);
            }

            try
            {
                await Task.Delay(ReconnectDelay, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ConsumeAsync(string queue, Func<string, ReadOnlyMemory<byte>, CancellationToken, Task> handle, CancellationToken cancellationToken)
    {
        await using var connection = await options.Value.CreateFactory("campus-worker").CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await MessagingTopology.DeclareAsync(channel, cancellationToken);
        await channel.BasicQosAsync(0, Prefetch, false, cancellationToken);

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        connection.ConnectionShutdownAsync += (_, _) =>
        {
            closed.TrySetResult();

            return Task.CompletedTask;
        };

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(channel, delivery, handle, cancellationToken);

        await channel.BasicConsumeAsync(queue, autoAck: false, consumer, cancellationToken);

        logger.LogInformation("Consuming {Queue}.", queue);

        await using var registration = cancellationToken.Register(() => closed.TrySetCanceled(cancellationToken));

        await closed.Task;
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        Func<string, ReadOnlyMemory<byte>, CancellationToken, Task> handle,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                await handle(delivery.RoutingKey, delivery.Body, cancellationToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, CancellationToken.None);

                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Left unacknowledged, so the broker delivers it again to the next worker.
                return;
            }
            catch (Exception e)
            {
                logger.LogWarning(e, "Handling {RoutingKey} failed (attempt {Attempt} of {Max}).", delivery.RoutingKey, attempt, MaxAttempts);

                if (attempt < MaxAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
                }
            }
        }

        logger.LogError("Giving up on {RoutingKey}, moving it to the dead-letter queue.", delivery.RoutingKey);

        await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, CancellationToken.None);
    }
}

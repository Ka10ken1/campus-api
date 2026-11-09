using CampusApi.Messaging.Events;
using RabbitMQ.Client;

namespace CampusApi.Messaging;

public static class MessagingTopology
{
    public const string Exchange = "campus.events";
    public const string DeadLetterExchange = "campus.events.dead";
    public const string PushQueue = "push-notifications";
    public const string PushDeadLetterQueue = "push-notifications.dead";

    private static readonly string[] PushRoutingKeys =
    [
        EventRoutingKeys.MessageSent,
        EventRoutingKeys.ConnectionRequestSent,
        EventRoutingKeys.ConnectionRequestAccepted,
        EventRoutingKeys.StudySessionInvited
    ];

    // Declared by both sides, so events published before the worker first starts wait in the queue.
    public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Fanout, durable: true, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(PushDeadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(PushDeadLetterQueue, DeadLetterExchange, string.Empty, cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            PushQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = DeadLetterExchange },
            cancellationToken: cancellationToken);

        foreach (var routingKey in PushRoutingKeys)
        {
            await channel.QueueBindAsync(PushQueue, Exchange, routingKey, cancellationToken: cancellationToken);
        }
    }
}

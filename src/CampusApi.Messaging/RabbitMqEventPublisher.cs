using System.Text.Json;
using CampusApi.Messaging.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CampusApi.Messaging;

public sealed class RabbitMqEventPublisher(
    IOptions<RabbitMqOptions> options,
    TimeProvider timeProvider,
    ILogger<RabbitMqEventPublisher> logger
) : IEventPublisher, IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;
    private DateTimeOffset _retryAt = DateTimeOffset.MinValue;

    // A failed publish is logged and never thrown, so an unavailable broker can't fail the user's request.
    public async Task PublishAsync<TEvent>(TEvent @event) where TEvent : IIntegrationEvent
    {
        using var cancellation = new CancellationTokenSource(Timeout);

        try
        {
            await _gate.WaitAsync(cancellation.Token);

            try
            {
                if (timeProvider.GetUtcNow() < _retryAt)
                {
                    logger.LogWarning("RabbitMQ is unavailable, dropping {RoutingKey}.", TEvent.RoutingKey);

                    return;
                }

                var channel = await GetChannelAsync(cancellation.Token);

                await channel.BasicPublishAsync(
                    MessagingTopology.Exchange,
                    TEvent.RoutingKey,
                    mandatory: false,
                    basicProperties: new BasicProperties { Persistent = true, ContentType = "application/json" },
                    body: JsonSerializer.SerializeToUtf8Bytes(@event, MessagingJson.Options),
                    cancellationToken: cancellation.Token);
            }
            catch
            {
                _retryAt = timeProvider.GetUtcNow() + RetryAfterFailure;

                await CloseAsync();

                throw;
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (Exception e)
        {
            logger.LogError(e, "Could not publish {RoutingKey}.", TEvent.RoutingKey);
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await CloseAsync();

        _connection = await options.Value.CreateFactory("campus-api").CreateConnectionAsync(cancellationToken);

        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        await MessagingTopology.DeclareAsync(_channel, cancellationToken);

        return _channel;
    }

    private async Task CloseAsync()
    {
        try
        {
            if (_channel is not null) await _channel.DisposeAsync();
            if (_connection is not null) await _connection.DisposeAsync();
        }
        catch (Exception e)
        {
            logger.LogDebug(e, "Error while closing the RabbitMQ connection.");
        }

        _channel = null;
        _connection = null;
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync();
        _gate.Dispose();
    }
}

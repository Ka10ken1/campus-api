using System.Text.Json;
using CampusApi.Messaging;
using CampusApi.Messaging.Events;
using Hangfire;

namespace CampusApi.Worker.PushNotifications;

public class PushNotificationJob(
    PushNotificationBuilder builder,
    IPushSender sender,
    ILogger<PushNotificationJob> logger
)
{
    [AutomaticRetry(Attempts = 5)]
    public async Task HandleAsync(string routingKey, string payload, CancellationToken cancellationToken)
    {
        var notification = routingKey switch
        {
            EventRoutingKeys.MessageSent => await builder.BuildAsync(Read<MessageSent>(payload), cancellationToken),
            EventRoutingKeys.ConnectionRequestSent => await builder.BuildAsync(Read<ConnectionRequestSent>(payload), cancellationToken),
            EventRoutingKeys.ConnectionRequestAccepted => await builder.BuildAsync(Read<ConnectionRequestAccepted>(payload), cancellationToken),
            EventRoutingKeys.StudySessionInvited => await builder.BuildAsync(Read<StudySessionInvited>(payload), cancellationToken),
            _ => IgnoreUnknown(routingKey)
        };

        if (notification is null)
        {
            return;
        }

        await sender.SendAsync(notification, cancellationToken);
    }

    private PushNotification? IgnoreUnknown(string routingKey)
    {
        logger.LogWarning("Ignoring an unknown event {RoutingKey}.", routingKey);

        return null;
    }

    private static T Read<T>(string payload)
    {
        return JsonSerializer.Deserialize<T>(payload, MessagingJson.Options)
            ?? throw new InvalidOperationException($"Couldn't read the {typeof(T).Name} event.");
    }
}

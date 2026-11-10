namespace CampusApi.Worker.PushNotifications;

public class LoggingPushNotificationSender(ILogger<LoggingPushNotificationSender> logger) : IPushNotificationSender
{
    public Task SendAsync(PushNotification notification, CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "Firebase isn't configured, so '{Title}' for {Count} user(s) wasn't sent.",
            notification.Message.Title,
            notification.UserIds.Count);

        return Task.CompletedTask;
    }
}

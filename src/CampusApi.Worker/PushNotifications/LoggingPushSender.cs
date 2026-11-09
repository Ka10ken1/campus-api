namespace CampusApi.Worker.PushNotifications;

public class LoggingPushSender(ILogger<LoggingPushSender> logger) : IPushSender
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

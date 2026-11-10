namespace CampusApi.Worker.PushNotifications;

public interface IPushNotificationSender
{
    Task SendAsync(PushNotification notification, CancellationToken cancellationToken);
}

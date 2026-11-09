namespace CampusApi.Worker.PushNotifications;

public interface IPushSender
{
    Task SendAsync(PushNotification notification, CancellationToken cancellationToken);
}

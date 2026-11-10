using CampusApi.Worker.PushNotifications;

namespace CampusApi.UnitTests.Helpers;

public class RecordingPushNotificationSender : IPushNotificationSender
{
    public List<PushNotification> Sent { get; } = [];

    public Task SendAsync(PushNotification notification, CancellationToken cancellationToken)
    {
        Sent.Add(notification);

        return Task.CompletedTask;
    }
}

using CampusApi.Data;
using CampusApi.Messaging;
using CampusApi.Messaging.Events;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.PushNotifications.Consumers;

public class ConnectionRequestAcceptedPushConsumer(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender
) : IEventConsumer<ConnectionRequestAccepted>
{
    public async Task ConsumeAsync(ConnectionRequestAccepted connectionRequestAccepted, CancellationToken cancellationToken)
    {
        var accepterName = await dbContext.Users
            .Where(x => x.Id == connectionRequestAccepted.AccepterId)
            .Select(x => x.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);

        if (accepterName is null)
        {
            return;
        }

        var message = new PushMessage(
            PushChannels.Connections,
            "Connection accepted",
            $"{accepterName} accepted your connection request",
            new Dictionary<string, string> { ["type"] = "connection_accepted", ["userId"] = connectionRequestAccepted.AccepterId.ToString() });

        await pushNotificationSender.SendAsync(new PushNotification([connectionRequestAccepted.RequesterId], message), cancellationToken);
    }
}

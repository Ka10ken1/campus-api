using CampusApi.Data;
using CampusApi.Messaging;
using CampusApi.Messaging.Events;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.PushNotifications.Consumers;

public class ConnectionRequestSentPushConsumer(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender
) : IEventConsumer<ConnectionRequestSent>
{
    public async Task ConsumeAsync(ConnectionRequestSent connectionRequestSent, CancellationToken cancellationToken)
    {
        var requesterName = await dbContext.Users
            .Where(x => x.Id == connectionRequestSent.RequesterId)
            .Select(x => x.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);

        if (requesterName is null)
        {
            return;
        }

        var message = new PushMessage(
            PushChannels.Connections,
            "New connection request",
            $"{requesterName} wants to connect with you",
            new Dictionary<string, string> { ["type"] = "connection_request", ["userId"] = connectionRequestSent.RequesterId.ToString() });

        await pushNotificationSender.SendAsync(new PushNotification([connectionRequestSent.ReceiverId], message), cancellationToken);
    }
}

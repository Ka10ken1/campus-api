using CampusApi.Worker.PushNotifications;
using CampusApi.Data;
using MassTransit;
using CampusApi.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.ConnectionRequests;

public class ConnectionRequestAcceptedPushConsumer(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender
) : IConsumer<ConnectionRequestAcceptedMessage>
{
    public async Task Consume(ConsumeContext<ConnectionRequestAcceptedMessage> context)
    {
        var connectionRequestAccepted = context.Message;
        var cancellationToken = context.CancellationToken;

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

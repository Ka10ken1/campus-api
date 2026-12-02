using CampusApi.Worker.PushNotifications;
using CampusApi.Data;
using MassTransit;
using CampusApi.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.ConnectionRequests;

public class ConnectionRequestSentPushConsumer(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender
) : IConsumer<ConnectionRequestSentMessage>
{
    public async Task Consume(ConsumeContext<ConnectionRequestSentMessage> context)
    {
        var connectionRequestSent = context.Message;
        var cancellationToken = context.CancellationToken;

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

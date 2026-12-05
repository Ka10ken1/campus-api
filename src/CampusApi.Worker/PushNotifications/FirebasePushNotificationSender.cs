using CampusApi.Data.Enums.Users;
using CampusApi.Data;
using FirebaseAdmin.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.PushNotifications;

public class FirebasePushNotificationSender(
    CampusDbContext dbContext,
    ILogger<FirebasePushNotificationSender> logger
) : IPushNotificationSender
{
    private const int BatchSize = 500;

    public async Task SendAsync(PushNotification notification, CancellationToken cancellationToken)
    {
        var tokens = await dbContext.DeviceTokens
            .Where(x => notification.UserIds.Contains(x.UserId) && x.User!.StatusId == UserStatusEnum.Active)
            .Select(x => x.Token)
            .ToListAsync(cancellationToken);

        foreach (var batch in tokens.Chunk(BatchSize))
        {
            var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(new MulticastMessage
            {
                Tokens = batch,
                Notification = new Notification { Title = notification.Message.Title, Body = notification.Message.Body },
                Data = notification.Message.Data.ToDictionary(),
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification { ChannelId = notification.Message.Channel }
                }
            }, cancellationToken);

            var failed = response.Responses
                .Select((result, index) => (result, token: batch[index]))
                .Where(x => !x.result.IsSuccess)
                .ToList();

            var stale = failed
                .Where(x => x.result.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
                .Select(x => x.token)
                .ToList();

            foreach (var other in failed.Where(x => !stale.Contains(x.token)))
            {
                logger.LogWarning(other.result.Exception, "Firebase rejected a notification.");
            }

            if (stale.Count > 0)
            {
                await dbContext.DeviceTokens
                    .Where(x => stale.Contains(x.Token))
                    .ExecuteDeleteAsync(cancellationToken);
            }
        }
    }
}

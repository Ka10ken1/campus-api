using CampusApi.Data;
using FirebaseAdmin.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Common.Push;

public class PushDispatcher(
    PushQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<PushDispatcher> logger
) : BackgroundService
{
    private const int BatchSize = 500;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(request, stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Could not send a push notification.");
            }
        }
    }

    private async Task SendAsync(PushRequest request, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CampusDbContext>();

        var tokens = await dbContext.DeviceTokens
            .Where(x => request.UserIds.Contains(x.UserId) && !x.User!.IsDeactivated)
            .Select(x => x.Token)
            .ToListAsync(cancellationToken);

        foreach (var batch in tokens.Chunk(BatchSize))
        {
            var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(new MulticastMessage
            {
                Tokens = batch,
                Notification = new Notification { Title = request.Message.Title, Body = request.Message.Body },
                Data = request.Message.Data.ToDictionary(),
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    Notification = new AndroidNotification { ChannelId = request.Message.Channel }
                }
            }, cancellationToken);

            var stale = response.Responses
                .Select((result, index) => (result, token: batch[index]))
                .Where(x => !x.result.IsSuccess
                            && x.result.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
                .Select(x => x.token)
                .ToList();

            if (stale.Count > 0)
            {
                await dbContext.DeviceTokens
                    .Where(x => stale.Contains(x.Token))
                    .ExecuteDeleteAsync(cancellationToken);
            }
        }
    }
}

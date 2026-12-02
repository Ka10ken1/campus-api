using CampusApi.Worker.PushNotifications;
using CampusApi.Data;
using MassTransit;
using CampusApi.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.StudySessions;

public class StudySessionInvitedPushConsumer(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender
) : IConsumer<StudySessionInvitedMessage>
{
    public async Task Consume(ConsumeContext<StudySessionInvitedMessage> context)
    {
        var studySessionInvited = context.Message;
        var cancellationToken = context.CancellationToken;

        var inviterName = await dbContext.Users
            .Where(x => x.Id == studySessionInvited.InviterId)
            .Select(x => x.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);

        if (inviterName is null)
        {
            return;
        }

        var message = new PushMessage(
            PushChannels.Sessions,
            "Study session invite",
            $"{inviterName} invited you to a study session",
            new Dictionary<string, string>
            {
                ["type"] = "study_session",
                ["sessionId"] = studySessionInvited.SessionId.ToString(),
                ["conversationId"] = studySessionInvited.ConversationId.ToString()
            });

        await pushNotificationSender.SendAsync(new PushNotification(studySessionInvited.InviteeIds, message), cancellationToken);
    }
}

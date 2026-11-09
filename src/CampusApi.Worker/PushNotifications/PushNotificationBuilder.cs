using CampusApi.Data;
using CampusApi.Messaging.Events;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.PushNotifications;

public class PushNotificationBuilder(CampusDbContext dbContext)
{
    private const int PreviewMaxLength = 120;

    public async Task<PushNotification?> BuildAsync(MessageSent message, CancellationToken cancellationToken)
    {
        var blockedBy = await dbContext.BlockedUsers
            .Where(x => x.BlockedUserId == message.SenderId && message.RecipientIds.Contains(x.UserId))
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        var recipientIds = message.RecipientIds.Except(blockedBy).ToList();

        if (recipientIds.Count == 0)
        {
            return null;
        }

        var senderName = await DisplayNameAsync(message.SenderId, cancellationToken);

        if (senderName is null)
        {
            return null;
        }

        var conversationName = await dbContext.Conversations
            .Where(x => x.Id == message.ConversationId)
            .Select(x => x.Name)
            .SingleOrDefaultAsync(cancellationToken);

        var preview = message.Body.Length <= PreviewMaxLength ? message.Body : message.Body[..PreviewMaxLength] + "…";

        return new PushNotification(
            recipientIds,
            new PushMessage(
                PushChannels.Messages,
                conversationName ?? senderName,
                conversationName is null ? preview : $"{senderName}: {preview}",
                new Dictionary<string, string> { ["type"] = "message", ["conversationId"] = message.ConversationId.ToString() }));
    }

    public async Task<PushNotification?> BuildAsync(ConnectionRequestSent request, CancellationToken cancellationToken)
    {
        var requesterName = await DisplayNameAsync(request.RequesterId, cancellationToken);

        if (requesterName is null)
        {
            return null;
        }

        return new PushNotification(
            [request.ReceiverId],
            new PushMessage(
                PushChannels.Connections,
                "New connection request",
                $"{requesterName} wants to connect with you",
                new Dictionary<string, string> { ["type"] = "connection_request", ["userId"] = request.RequesterId.ToString() }));
    }

    public async Task<PushNotification?> BuildAsync(ConnectionRequestAccepted request, CancellationToken cancellationToken)
    {
        var accepterName = await DisplayNameAsync(request.AccepterId, cancellationToken);

        if (accepterName is null)
        {
            return null;
        }

        return new PushNotification(
            [request.RequesterId],
            new PushMessage(
                PushChannels.Connections,
                "Connection accepted",
                $"{accepterName} accepted your connection request",
                new Dictionary<string, string> { ["type"] = "connection_accepted", ["userId"] = request.AccepterId.ToString() }));
    }

    public async Task<PushNotification?> BuildAsync(StudySessionInvited invite, CancellationToken cancellationToken)
    {
        var inviterName = await DisplayNameAsync(invite.InviterId, cancellationToken);

        if (inviterName is null)
        {
            return null;
        }

        return new PushNotification(
            invite.InviteeIds,
            new PushMessage(
                PushChannels.Sessions,
                "Study session invite",
                $"{inviterName} invited you to a study session",
                new Dictionary<string, string>
                {
                    ["type"] = "study_session",
                    ["sessionId"] = invite.SessionId.ToString(),
                    ["conversationId"] = invite.ConversationId.ToString()
                }));
    }

    private Task<string?> DisplayNameAsync(Guid userId, CancellationToken cancellationToken)
    {
        return dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => (string?)x.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
    }
}

using CampusApi.Worker.PushNotifications;
using CampusApi.Data;
using MassTransit;
using CampusApi.Messaging.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.Conversations;

public class MessageSentPushConsumer(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender
) : IConsumer<MessageSentMessage>
{
    private const int PreviewLength = 120;

    public async Task Consume(ConsumeContext<MessageSentMessage> context)
    {
        var messageSent = context.Message;
        var cancellationToken = context.CancellationToken;

        var blockedByIds = await dbContext.BlockedUsers
            .Where(x => x.BlockedUserId == messageSent.SenderId && messageSent.RecipientIds.Contains(x.UserId))
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        var recipientIds = messageSent.RecipientIds.Except(blockedByIds).ToList();

        var senderName = await dbContext.Users
            .Where(x => x.Id == messageSent.SenderId)
            .Select(x => x.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);

        var sent = await dbContext.Messages
            .Where(x => x.Id == messageSent.MessageId)
            .Select(x => new { x.Body, AttachmentContentType = x.AttachmentFile == null ? null : x.AttachmentFile.ContentType })
            .SingleOrDefaultAsync(cancellationToken);

        var groupName = await dbContext.Conversations
            .Where(x => x.Id == messageSent.ConversationId)
            .Select(x => x.Name)
            .SingleOrDefaultAsync(cancellationToken);

        if (recipientIds.Count == 0 || senderName is null || sent is null)
        {
            return;
        }

        var body = sent.Body.Length <= PreviewLength ? sent.Body : sent.Body[..PreviewLength] + "…";
        var attachment = sent.AttachmentContentType switch
        {
            null => null,
            "application/pdf" => "Document",
            _ => "Photo"
        };
        var preview = attachment is null ? body : body.Length == 0 ? attachment : $"{attachment}: {body}";

        var message = new PushMessage(
            PushChannels.Messages,
            groupName ?? senderName,
            groupName is null ? preview : $"{senderName}: {preview}",
            new Dictionary<string, string> { ["type"] = "message", ["conversationId"] = messageSent.ConversationId.ToString() });

        await pushNotificationSender.SendAsync(new PushNotification(recipientIds, message), cancellationToken);
    }
}

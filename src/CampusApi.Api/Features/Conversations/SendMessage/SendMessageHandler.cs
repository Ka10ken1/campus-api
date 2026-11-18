using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using CampusApi.Messaging.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.SendMessage;

public class SendMessageHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IMessagingPolicy messagingPolicy,
    IChatNotifier chatNotifier,
    IPublishEndpoint publishEndpoint
) : ICommandHandler<SendMessageCommand, MessageResponse>
{
    private const int BodyMaxLength = 2000;

    public async Task<MessageResponse> Handle(SendMessageCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var body = command.Body?.Trim();

        if (string.IsNullOrEmpty(body))
        {
            throw new BadRequestException("Message can't be empty.");
        }

        if (body.Length > BodyMaxLength)
        {
            throw new BadRequestException($"Message must be at most {BodyMaxLength} characters.");
        }

        var participant = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .SingleOrDefaultAsync(x => x.ConversationId == command.ConversationId && x.UserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(participant, nameof(Conversation), command.ConversationId);

        var recipientIds = await dbContext.ConversationParticipants
            .Where(x => x.ConversationId == command.ConversationId && x.UserId != userId)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        if (participant.Conversation!.Type == ConversationType.Direct
            && recipientIds is [var recipientId]
            && !await messagingPolicy.CanMessageAsync(userId, recipientId, cancellationToken))
        {
            throw new ForbiddenException("This user doesn't accept messages from you.");
        }

        var now = timeProvider.GetUtcNow();

        var message = new Message
        {
            Id = Guid.CreateVersion7(now),
            ConversationId = command.ConversationId,
            SenderId = userId,
            Body = body,
            CreatedAt = now
        };

        dbContext.Messages.Add(message);
        participant.Conversation!.LastMessageAt = now;
        participant.LastReadAt = now;

        await publishEndpoint.Publish(new MessageSentMessage
        {
            MessageId = message.Id,
            ConversationId = command.ConversationId,
            SenderId = userId,
            RecipientIds = recipientIds
        }, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new MessageResponse
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderId,
            Body = message.Body,
            CreatedAt = message.CreatedAt
        };

        // The sender is included so their other devices update too.
        await chatNotifier.MessageSentAsync([..recipientIds, userId], response);

        return response;
    }
}

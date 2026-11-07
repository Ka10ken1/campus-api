using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.StartConversation;

public class StartConversationHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IMessagingPolicy messagingPolicy
) : ICommandHandler<StartConversationCommand, Guid>
{
    public async Task<Guid> Handle(StartConversationCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (command.UserId == userId)
        {
            throw new BadRequestException("You can't start a conversation with yourself.");
        }

        var recipientExists = await dbContext.Users.AnyAsync(x => x.Id == command.UserId, cancellationToken);

        if (!recipientExists)
        {
            EntityNotFoundException.Throw(nameof(User), command.UserId);
        }

        var existingId = await dbContext.Conversations
            .Where(x => x.Type == ConversationType.Direct
                && x.Participants.Count == 2
                && x.Participants.Any(p => p.UserId == userId)
                && x.Participants.Any(p => p.UserId == command.UserId))
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingId is not null)
        {
            return existingId.Value;
        }

        if (!await messagingPolicy.CanMessageAsync(userId, command.UserId, cancellationToken))
        {
            throw new ForbiddenException("This user doesn't accept messages from you.");
        }

        var now = timeProvider.GetUtcNow();

        var conversation = new Conversation
        {
            Id = Guid.CreateVersion7(now),
            CreatedAt = now,
            Participants =
            [
                new ConversationParticipant { UserId = userId, JoinedAt = now },
                new ConversationParticipant { UserId = command.UserId, JoinedAt = now }
            ]
        };

        dbContext.Conversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return conversation.Id;
    }
}

using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Conversations.Shared;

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

        var directKey = string.CompareOrdinal(userId.ToString(), command.UserId.ToString()) < 0
            ? $"{userId}:{command.UserId}"
            : $"{command.UserId}:{userId}";

        var existingId = await FindDirectAsync(directKey, cancellationToken);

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
            DirectKey = directKey,
            MediaStoreId = Guid.NewGuid(),
            CreatedAt = now,
            Participants =
            [
                new ConversationParticipant { UserId = userId, JoinedAt = now },
                new ConversationParticipant { UserId = command.UserId, JoinedAt = now }
            ]
        };

        dbContext.Conversations.Add(conversation);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            dbContext.Entry(conversation).State = EntityState.Detached;

            return await FindDirectAsync(directKey, cancellationToken)
                ?? throw new ConflictException("Couldn't start the conversation. Please try again.");
        }

        return conversation.Id;
    }

    private Task<Guid?> FindDirectAsync(string directKey, CancellationToken cancellationToken)
    {
        return dbContext.Conversations
            .Where(x => x.DirectKey == directKey)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}

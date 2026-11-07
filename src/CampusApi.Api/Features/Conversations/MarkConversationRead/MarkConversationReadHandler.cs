using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.MarkConversationRead;

public class MarkConversationReadHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier
) : ICommandHandler<MarkConversationReadCommand, Unit>
{
    public async Task<Unit> Handle(MarkConversationReadCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var updated = await dbContext.ConversationParticipants
            .Where(x => x.ConversationId == command.ConversationId && x.UserId == userId)
            .ExecuteUpdateAsync(x => x.SetProperty(p => p.LastReadAt, now), cancellationToken);

        if (updated == 0)
        {
            EntityNotFoundException.Throw(nameof(Conversation), command.ConversationId);
        }

        var participantIds = await dbContext.ConversationParticipants
            .Where(x => x.ConversationId == command.ConversationId)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);

        await chatNotifier.ConversationReadAsync(participantIds, new ConversationReadEvent
        {
            ConversationId = command.ConversationId,
            UserId = userId,
            ReadAt = now
        });

        return Unit.Value;
    }
}

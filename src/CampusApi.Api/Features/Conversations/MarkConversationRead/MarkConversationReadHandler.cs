using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.MarkConversationRead;

public class MarkConversationReadHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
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

        return Unit.Value;
    }
}

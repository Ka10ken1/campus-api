using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.RemoveGroupMember;

public class RemoveGroupMemberHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IChatNotifier chatNotifier
) : ICommandHandler<RemoveGroupMemberCommand, Unit>
{
    public async Task<Unit> Handle(RemoveGroupMemberCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var participants = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .Where(x => x.ConversationId == command.GroupId && x.Conversation!.Type == ConversationType.Group)
            .ToListAsync(cancellationToken);

        var me = participants.FirstOrDefault(x => x.UserId == userId);

        EntityNotFoundException.ThrowIfNull(me, nameof(Conversation), command.GroupId);

        var target = participants.FirstOrDefault(x => x.UserId == command.UserId);

        EntityNotFoundException.ThrowIfNull(target, nameof(User), command.UserId);

        var isLeaving = target.UserId == userId;

        if (!isLeaving && me.Role != ParticipantRole.Owner)
        {
            throw new ForbiddenException("Only the group owner can do this.");
        }

        var remaining = participants.Where(x => x.UserId != target.UserId).OrderBy(x => x.JoinedAt).ToList();

        if (remaining.Count == 0)
        {
            dbContext.Conversations.Remove(target.Conversation!);
        }
        else
        {
            if (target.Role == ParticipantRole.Owner)
            {
                remaining[0].Role = ParticipantRole.Owner;
            }

            dbContext.ConversationParticipants.Remove(target);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await dbContext.CalendarEvents
            .Where(x => x.OwnerUserId == target.UserId && x.StudySession!.ConversationId == command.GroupId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.StudySessionParticipants
            .Where(x => x.UserId == target.UserId && x.StudySession!.ConversationId == command.GroupId)
            .ExecuteDeleteAsync(cancellationToken);

        await chatNotifier.GroupChangedAsync(participants.Select(x => x.UserId), command.GroupId);

        return Unit.Value;
    }
}

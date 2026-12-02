using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Messaging;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Groups.Shared;

namespace CampusApi.Api.Features.Groups.RemoveGroupMember;

public class RemoveGroupMemberHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IGroupAccess groupAccess,
    IChatNotifier chatNotifier
) : ICommandHandler<RemoveGroupMemberCommand, Unit>
{
    public async Task<Unit> Handle(RemoveGroupMemberCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var membership = await groupAccess.GetMembershipAsync(command.GroupId, userId, cancellationToken);

        var target = membership.Participants.FirstOrDefault(x => x.UserId == command.UserId);

        EntityNotFoundException.ThrowIfNull(target, nameof(User), command.UserId);

        var isLeaving = target.UserId == userId;

        if (!isLeaving)
        {
            membership.EnsureOwner();
        }

        var remaining = membership.Participants.Where(x => x.UserId != target.UserId).OrderBy(x => x.JoinedAt).ToList();

        if (remaining.Count == 0)
        {
            dbContext.Conversations.Remove(membership.Group);
        }
        else
        {
            if (target.Role == ParticipantRoleEnum.Owner)
            {
                remaining[0].Role = ParticipantRoleEnum.Owner;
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

        await chatNotifier.GroupChangedAsync(membership.MemberIds, command.GroupId);

        return Unit.Value;
    }
}

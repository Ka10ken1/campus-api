using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Connections;
using CampusApi.Data.Enums.Messaging;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Groups.Shared;

namespace CampusApi.Api.Features.Groups.AddGroupMembers;

public class AddGroupMembersHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IGroupAccess groupAccess,
    IChatNotifier chatNotifier
) : ICommandHandler<AddGroupMembersCommand, Unit>
{
    public async Task<Unit> Handle(AddGroupMembersCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var requestedIds = (command.UserIds ?? []).Where(x => x != userId).Distinct().ToList();

        if (requestedIds.Count == 0)
        {
            throw new BadRequestException("Choose at least one person to add.");
        }

        var membership = await groupAccess.GetAsOwnerAsync(command.GroupId, userId, cancellationToken);

        var newIds = requestedIds.Where(x => membership.Participants.All(p => p.UserId != x)).ToList();

        if (newIds.Count == 0)
        {
            return Unit.Value;
        }

        if (membership.Participants.Count + newIds.Count > GroupLimits.MaxMembers)
        {
            throw new BadRequestException($"A group can have at most {GroupLimits.MaxMembers} members.");
        }

        var connectedIds = await dbContext.ConnectionRequests
            .Where(x => x.Status == ConnectionRequestStatusEnum.Accepted && (x.RequesterUserId == userId || x.ReceiverUserId == userId))
            .Select(x => x.RequesterUserId == userId ? x.ReceiverUserId : x.RequesterUserId)
            .ToListAsync(cancellationToken);

        if (newIds.Any(x => !connectedIds.Contains(x)))
        {
            throw new ForbiddenException("You can only add people you're connected with.");
        }

        var activeCount = await dbContext.Users.CountAsync(x => newIds.Contains(x.Id), cancellationToken);

        if (activeCount != newIds.Count)
        {
            throw new BadRequestException("Some of these people can't be added.");
        }

        var now = timeProvider.GetUtcNow();

        dbContext.ConversationParticipants.AddRange(newIds.Select(x => new ConversationParticipant
        {
            ConversationId = command.GroupId,
            UserId = x,
            Role = ParticipantRoleEnum.Member,
            JoinedAt = now
        }));

        await dbContext.SaveChangesAsync(cancellationToken);

        await chatNotifier.GroupChangedAsync([..membership.MemberIds, ..newIds], command.GroupId);

        return Unit.Value;
    }
}

using CampusApi.Api.Common.Exceptions;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.Shared;

public record GroupMembership(Conversation Group, List<ConversationParticipant> Participants, ConversationParticipant Me)
{
    public IEnumerable<Guid> MemberIds => Participants.Select(x => x.UserId);

    public void EnsureOwner()
    {
        if (Me.Role != ParticipantRoleEnum.Owner)
        {
            throw new ForbiddenException("Only the group owner can do this.");
        }
    }
}

public interface IGroupAccess
{
    Task<GroupMembership> GetMembershipAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);

    Task<GroupMembership> GetAsOwnerAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);
}

public class GroupAccess(CampusDbContext dbContext) : IGroupAccess
{
    public async Task<GroupMembership> GetMembershipAsync(Guid groupId, Guid userId, CancellationToken cancellationToken)
    {
        var participants = await dbContext.ConversationParticipants
            .Include(x => x.Conversation)
            .Where(x => x.ConversationId == groupId && x.Conversation!.Type == ConversationTypeEnum.Group)
            .ToListAsync(cancellationToken);

        var me = participants.FirstOrDefault(x => x.UserId == userId);

        EntityNotFoundException.ThrowIfNull(me, nameof(Conversation), groupId);

        return new GroupMembership(me.Conversation!, participants, me);
    }

    public async Task<GroupMembership> GetAsOwnerAsync(Guid groupId, Guid userId, CancellationToken cancellationToken)
    {
        var membership = await GetMembershipAsync(groupId, userId, cancellationToken);

        membership.EnsureOwner();

        return membership;
    }
}

using CampusApi.Data;
using CampusApi.Data.Enums.Connections;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.Shared;

public class MessagingPolicy(CampusDbContext dbContext) : IMessagingPolicy
{
    public async Task<bool> CanMessageAsync(Guid senderId, Guid recipientId, CancellationToken cancellationToken)
    {
        if (senderId == recipientId)
        {
            return false;
        }

        var blocked = await dbContext.BlockedUsers
            .AnyAsync(x => (x.UserId == senderId && x.BlockedUserId == recipientId)
                || (x.UserId == recipientId && x.BlockedUserId == senderId), cancellationToken);

        if (blocked)
        {
            return false;
        }

        var connected = await dbContext.ConnectionRequests
            .AnyAsync(x => x.Status == ConnectionRequestStatusEnum.Accepted
                && ((x.RequesterUserId == senderId && x.ReceiverUserId == recipientId)
                    || (x.RequesterUserId == recipientId && x.ReceiverUserId == senderId)), cancellationToken);

        if (connected)
        {
            return true;
        }

        var permission = await dbContext.Users
            .Where(x => x.Id == recipientId)
            .Select(x => (MessagePermissionEnum?)x.MessagePermission)
            .SingleOrDefaultAsync(cancellationToken);

        switch (permission)
        {
            case MessagePermissionEnum.Everyone:
                return true;
            case MessagePermissionEnum.SameUniversity:
                return await SameUniversityAsync(senderId, recipientId, cancellationToken);
            default:
                return false;
        }
    }

    private async Task<bool> SameUniversityAsync(Guid firstUserId, Guid secondUserId, CancellationToken cancellationToken)
    {
        var universityIds = await dbContext.Enrollments
            .Where(x => x.EndedAt == null && (x.UserId == firstUserId || x.UserId == secondUserId))
            .Select(x => new { x.UserId, x.UniversityId })
            .ToListAsync(cancellationToken);

        var first = universityIds.FirstOrDefault(x => x.UserId == firstUserId);
        var second = universityIds.FirstOrDefault(x => x.UserId == secondUserId);

        return first is not null && second is not null && first.UniversityId == second.UniversityId;
    }
}

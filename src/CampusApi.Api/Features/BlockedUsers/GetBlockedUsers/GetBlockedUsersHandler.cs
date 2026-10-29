using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.BlockedUsers.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.BlockedUsers.GetBlockedUsers;

public class GetBlockedUsersHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetBlockedUsersQuery, List<BlockedUserResponse>>
{
    public async Task<List<BlockedUserResponse>> Handle(GetBlockedUsersQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        return await dbContext.BlockedUsers
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new BlockedUserResponse
            {
                Id = x.BlockedUserId,
                DisplayName = x.Blocked!.DisplayName,
                AvatarUrl = x.Blocked.AvatarUrl,
                BlockedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}

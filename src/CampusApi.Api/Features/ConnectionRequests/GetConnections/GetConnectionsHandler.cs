using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Data;
using CampusApi.Data.Enums.Connections;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.GetConnections;

public class GetConnectionsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetConnectionsQuery, List<ConnectionResponse>>
{
    public async Task<List<ConnectionResponse>> Handle(GetConnectionsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        return await dbContext.ConnectionRequests
            .Where(x => x.Status == ConnectionRequestStatusEnum.Accepted
                        && (x.RequesterUserId == userId || x.ReceiverUserId == userId))
            .OrderByDescending(x => x.RespondedAt)
            .Select(x => new ConnectionResponse
            {
                UserId = x.RequesterUserId == userId ? x.ReceiverUserId : x.RequesterUserId,
                DisplayName = x.RequesterUserId == userId ? x.ReceiverUser!.DisplayName : x.RequesterUser!.DisplayName,
                AvatarUrl = x.RequesterUserId == userId ? x.ReceiverUser!.AvatarUrl : x.RequesterUser!.AvatarUrl,
                ConnectedAt = x.RespondedAt!.Value
            })
            .ToListAsync(cancellationToken);
    }
}

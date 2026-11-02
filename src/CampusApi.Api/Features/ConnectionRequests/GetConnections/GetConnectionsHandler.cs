using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Data;
using CampusApi.Data.Enums;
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
            .Where(x => x.Status == ConnectionRequestStatus.Accepted
                        && (x.RequesterId == userId || x.ReceiverId == userId))
            .OrderByDescending(x => x.RespondedAt)
            .Select(x => new ConnectionResponse
            {
                UserId = x.RequesterId == userId ? x.ReceiverId : x.RequesterId,
                DisplayName = x.RequesterId == userId ? x.Receiver!.DisplayName : x.Requester!.DisplayName,
                AvatarUrl = x.RequesterId == userId ? x.Receiver!.AvatarUrl : x.Requester!.AvatarUrl,
                ConnectedAt = x.RespondedAt!.Value
            })
            .ToListAsync(cancellationToken);
    }
}

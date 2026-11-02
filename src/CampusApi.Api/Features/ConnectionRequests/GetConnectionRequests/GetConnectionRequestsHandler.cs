using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ConnectionRequests.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ConnectionRequests.GetConnectionRequests;

public class GetConnectionRequestsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetConnectionRequestsQuery, List<ConnectionRequestResponse>>
{
    public async Task<List<ConnectionRequestResponse>> Handle(GetConnectionRequestsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var requests = dbContext.ConnectionRequests
            .Where(x => x.Status == query.Status);

        var withOtherUser = query.Direction == ConnectionRequestDirection.Incoming
            ? requests .Where(x => x.ReceiverId == userId)
                .Select(x => new { Request = x, Other = x.Requester! })
            : requests.Where(x => x.RequesterId == userId)
                .Select(x => new { Request = x, Other = x.Receiver! });

        return await withOtherUser
            .OrderByDescending(x => x.Request.CreatedAt)
            .Select(x => new ConnectionRequestResponse
            {
                Id = x.Request.Id,
                UserId = x.Other.Id,
                DisplayName = x.Other.DisplayName,
                AvatarUrl = x.Other.AvatarUrl,
                Status = x.Request.Status,
                CreatedAt = x.Request.CreatedAt,
                RespondedAt = x.Request.RespondedAt
            })
            .ToListAsync(cancellationToken);
    }
}

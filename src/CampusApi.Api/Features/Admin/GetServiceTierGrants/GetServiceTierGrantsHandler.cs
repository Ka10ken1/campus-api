using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.GetServiceTierGrants;

public class GetServiceTierGrantsHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider
) : IQueryHandler<GetServiceTierGrantsQuery, List<AdminServiceTierGrantResponse>>
{
    public async Task<List<AdminServiceTierGrantResponse>> Handle(GetServiceTierGrantsQuery query, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var userExists = await dbContext.Users.IgnoreQueryFilters().AnyAsync(x => x.Id == query.UserId, cancellationToken);

        if (!userExists)
        {
            EntityNotFoundException.Throw(nameof(User), query.UserId);
        }

        return await dbContext.ServiceTierGrants
            .IgnoreQueryFilters()
            .Where(x => x.UserId == query.UserId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AdminServiceTierGrantResponse
            {
                Id = x.Id,
                ServiceTier = x.ServiceTierId,
                Source = x.Source,
                StartsAt = x.StartsAt,
                EndsAt = x.EndsAt,
                RevokedAt = x.RevokedAt,
                IsActive = x.RevokedAt == null && x.StartsAt <= now && (x.EndsAt == null || x.EndsAt > now),
                GrantedByUser = x.GrantedByUser == null ? null : new AdminUserResponse
                {
                    Id = x.GrantedByUser.Id,
                    DisplayName = x.GrantedByUser.DisplayName
                },
                RevokedByUser = x.RevokedByUser == null ? null : new AdminUserResponse
                {
                    Id = x.RevokedByUser.Id,
                    DisplayName = x.RevokedByUser.DisplayName
                },
                Note = x.Note,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }
}

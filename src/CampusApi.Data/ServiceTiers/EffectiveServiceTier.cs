using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Data.ServiceTiers;

public static class EffectiveServiceTier
{
    public static async Task<ServiceTierEnum> GetAsync(CampusDbContext dbContext, Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await dbContext.ServiceTierGrants
            .Where(x => x.UserId == userId
                && x.RevokedAt == null
                && x.StartsAt <= now
                && (x.EndsAt == null || x.EndsAt > now))
            .MaxAsync(x => (ServiceTierEnum?)x.ServiceTierId, cancellationToken) ?? ServiceTierEnum.Free;
}

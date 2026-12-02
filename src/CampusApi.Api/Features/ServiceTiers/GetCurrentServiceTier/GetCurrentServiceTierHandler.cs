using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.ServiceTiers.Dtos;
using CampusApi.Data;
using CampusApi.Data.Enums.ServiceTiers;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ServiceTiers.GetCurrentServiceTier;

public class GetCurrentServiceTierHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IServiceTierLimits serviceTierLimits
) : IQueryHandler<GetCurrentServiceTierQuery, CurrentServiceTierResponse>
{
    public async Task<CurrentServiceTierResponse> Handle(GetCurrentServiceTierQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var tier = await serviceTierLimits.GetTierAsync(userId, cancellationToken);

        var grant = await dbContext.ServiceTierGrants
            .Where(x => x.UserId == userId
                && x.ServiceTierId == tier
                && x.RevokedAt == null
                && x.StartsAt <= now
                && (x.EndsAt == null || x.EndsAt > now))
            .OrderBy(x => x.EndsAt == null ? 0 : 1)
            .ThenByDescending(x => x.EndsAt)
            .Select(x => new { x.Source, x.EndsAt })
            .FirstOrDefaultAsync(cancellationToken);

        var tierName = await dbContext.ServiceTiers
            .Where(x => x.Id == tier)
            .Select(x => x.Name)
            .SingleAsync(cancellationToken);

        var featureNames = await dbContext.Features
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var features = new List<CurrentFeatureLimitResponse>();

        foreach (var limit in await serviceTierLimits.GetLimitsAsync(tier, cancellationToken))
        {
            long? used = null;
            DateTimeOffset? resetsAt = null;

            if (limit.Kind == FeatureKindEnum.Quota)
            {
                var usage = await serviceTierLimits.GetQuotaUsageAsync(userId, limit, cancellationToken);

                used = usage.Used;
                resetsAt = usage.ResetsAt;
            }
            else if (limit.Kind == FeatureKindEnum.MaxCount)
            {
                used = await serviceTierLimits.CountAsync(userId, limit.Feature, cancellationToken);
            }

            features.Add(new CurrentFeatureLimitResponse
            {
                Feature = limit.Feature,
                Name = featureNames[limit.Feature],
                Kind = limit.Kind,
                Period = limit.Period,
                IsEnabled = limit.IsEnabled,
                Limit = limit.Limit,
                Used = used,
                ResetsAt = resetsAt
            });
        }

        return new CurrentServiceTierResponse
        {
            Id = tier,
            Name = tierName,
            Source = grant?.Source,
            EndsAt = grant?.EndsAt,
            Features = features
        };
    }
}

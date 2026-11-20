using CampusApi.Api.Common.Exceptions;
using CampusApi.Data;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CampusApi.Api.Common.ServiceTiers;

public class ServiceTierLimits(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IMemoryCache memoryCache,
    IEnumerable<IFeatureCounter> featureCounters
) : IServiceTierLimits
{
    private const string LimitsCacheKey = "service-tier-limits";

    private static readonly TimeSpan LimitsCacheDuration = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RollingWindow = TimeSpan.FromHours(24);

    private readonly Dictionary<Guid, ServiceTierEnum> _tiers = [];

    public async Task<ServiceTierEnum> GetTierAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (_tiers.TryGetValue(userId, out var cached))
        {
            return cached;
        }

        var now = timeProvider.GetUtcNow();

        var tier = await dbContext.ServiceTierGrants
            .Where(x => x.UserId == userId
                && x.RevokedAt == null
                && x.StartsAt <= now
                && (x.EndsAt == null || x.EndsAt > now))
            .MaxAsync(x => (ServiceTierEnum?)x.ServiceTierId, cancellationToken) ?? ServiceTierEnum.Free;

        _tiers[userId] = tier;

        return tier;
    }

    public async Task<FeatureLimit> GetLimitAsync(Guid userId, FeatureEnum feature, CancellationToken cancellationToken)
    {
        var tier = await GetTierAsync(userId, cancellationToken);
        var limits = await GetLimitsAsync(tier, cancellationToken);

        return limits.SingleOrDefault(x => x.Feature == feature)
            ?? throw new InvalidOperationException($"Service tier '{tier}' has no limit configured for feature '{feature}'.");
    }

    public async Task<IReadOnlyList<FeatureLimit>> GetLimitsAsync(ServiceTierEnum tier, CancellationToken cancellationToken)
    {
        var all = await memoryCache.GetOrCreateAsync(LimitsCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = LimitsCacheDuration;

            var rows = await dbContext.ServiceTierLimits
                .AsNoTracking()
                .Select(x => new
                {
                    x.ServiceTierId,
                    Limit = new FeatureLimit(x.FeatureId, x.Feature!.Kind, x.Feature.Period, x.IsEnabled, x.Limit)
                })
                .ToListAsync(cancellationToken);

            return rows
                .GroupBy(x => x.ServiceTierId)
                .ToDictionary(x => x.Key, x => (IReadOnlyList<FeatureLimit>)x.Select(r => r.Limit).OrderBy(r => r.Feature).ToList());
        });

        return all!.GetValueOrDefault(tier) ?? [];
    }

    public async Task EnsureAllowedAsync(Guid userId, FeatureEnum feature, long? requestedValue, CancellationToken cancellationToken)
    {
        var limit = await GetLimitAsync(userId, feature, cancellationToken);

        switch (limit.Kind)
        {
            case FeatureKind.Toggle:
                if (!limit.IsEnabled)
                {
                    throw new ServiceTierLimitException(feature, null, null, "Your service tier doesn't include this feature.");
                }

                return;

            case FeatureKind.MaxSize:
                if (requestedValue is null)
                {
                    throw new InvalidOperationException($"Feature '{feature}' needs a requested value to check.");
                }

                if (!limit.IsEnabled || requestedValue > limit.Limit)
                {
                    throw new ServiceTierLimitException(feature, limit.IsEnabled ? limit.Limit : 0, null, "This is larger than your service tier allows.");
                }

                return;

            case FeatureKind.MaxCount:
                var count = await CountAsync(userId, feature, cancellationToken)
                    ?? throw new InvalidOperationException($"No counter is registered for feature '{feature}'.");

                if (!limit.IsEnabled || count >= limit.Limit)
                {
                    throw new ServiceTierLimitException(feature, limit.IsEnabled ? limit.Limit : 0, null, "You've reached the maximum your service tier allows.");
                }

                return;

            default:
                throw new InvalidOperationException($"Feature '{feature}' is a quota; consume it instead.");
        }
    }

    public async Task<Guid> ConsumeAsync(Guid userId, FeatureEnum feature, CancellationToken cancellationToken)
    {
        var limit = await GetLimitAsync(userId, feature, cancellationToken);

        if (limit.Kind != FeatureKind.Quota)
        {
            throw new InvalidOperationException($"Feature '{feature}' is not a quota.");
        }

        if (!limit.IsEnabled)
        {
            throw new ServiceTierLimitException(feature, 0, null, "Your service tier doesn't include this feature.");
        }

        var now = timeProvider.GetUtcNow();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (limit.Limit is { } max)
        {
            await dbContext.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock({(int)feature}, {LockKey(userId)})", cancellationToken);

            var usage = await GetQuotaUsageAsync(userId, limit, cancellationToken);

            if (usage.Used >= max)
            {
                throw new ServiceTierLimitException(feature, max, usage.ResetsAt, "You've reached your service tier's limit for this feature.");
            }
        }

        var featureUsage = new FeatureUsage
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            FeatureId = feature,
            OccurredAt = now
        };

        dbContext.FeatureUsages.Add(featureUsage);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return featureUsage.Id;
    }

    public Task ReleaseAsync(Guid usageId, CancellationToken cancellationToken)
    {
        return dbContext.FeatureUsages
            .Where(x => x.Id == usageId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<QuotaUsage> GetQuotaUsageAsync(Guid userId, FeatureLimit limit, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var usages = dbContext.FeatureUsages.Where(x => x.UserId == userId && x.FeatureId == limit.Feature);

        switch (limit.Period)
        {
            case FeaturePeriod.Rolling24Hours:
            {
                var windowStart = now - RollingWindow;
                var inWindow = usages.Where(x => x.OccurredAt > windowStart);

                var used = await inWindow.LongCountAsync(cancellationToken);
                var oldest = await inWindow.MinAsync(x => (DateTimeOffset?)x.OccurredAt, cancellationToken);

                return new QuotaUsage(used, oldest + RollingWindow);
            }

            case FeaturePeriod.CalendarMonth:
            {
                var monthStart = new DateTimeOffset(now.UtcDateTime.Year, now.UtcDateTime.Month, 1, 0, 0, 0, TimeSpan.Zero);

                var used = await usages.LongCountAsync(x => x.OccurredAt >= monthStart, cancellationToken);

                return new QuotaUsage(used, monthStart.AddMonths(1));
            }

            default:
                throw new InvalidOperationException($"Feature '{limit.Feature}' has no quota period.");
        }
    }

    public async Task<long?> CountAsync(Guid userId, FeatureEnum feature, CancellationToken cancellationToken)
    {
        var counter = featureCounters.SingleOrDefault(x => x.Feature == feature);

        return counter is null ? null : await counter.CountAsync(userId, cancellationToken);
    }

    public void InvalidateLimits()
    {
        memoryCache.Remove(LimitsCacheKey);
    }

    private static int LockKey(Guid userId) => BitConverter.ToInt32(userId.ToByteArray(), 0);
}

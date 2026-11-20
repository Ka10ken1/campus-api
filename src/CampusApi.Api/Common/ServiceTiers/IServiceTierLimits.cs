using CampusApi.Data.Enums;

namespace CampusApi.Api.Common.ServiceTiers;

public interface IServiceTierLimits
{
    Task<ServiceTierEnum> GetTierAsync(Guid userId, CancellationToken cancellationToken);

    Task<FeatureLimit> GetLimitAsync(Guid userId, FeatureEnum feature, CancellationToken cancellationToken);

    Task<IReadOnlyList<FeatureLimit>> GetLimitsAsync(ServiceTierEnum tier, CancellationToken cancellationToken);

    Task EnsureAllowedAsync(Guid userId, FeatureEnum feature, long? requestedValue, CancellationToken cancellationToken);

    Task<Guid> ConsumeAsync(Guid userId, FeatureEnum feature, CancellationToken cancellationToken);

    Task ReleaseAsync(Guid usageId, CancellationToken cancellationToken);

    Task<QuotaUsage> GetQuotaUsageAsync(Guid userId, FeatureLimit limit, CancellationToken cancellationToken);

    Task<long?> CountAsync(Guid userId, FeatureEnum feature, CancellationToken cancellationToken);

    void InvalidateLimits();
}

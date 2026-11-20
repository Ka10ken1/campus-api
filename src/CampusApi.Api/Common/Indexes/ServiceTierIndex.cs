using CampusApi.Api.Common.ServiceTiers;
using CampusApi.Data;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Common.Indexes;

public record ServiceTierIndexItem(ServiceTierEnum Id, string Name, IReadOnlyDictionary<FeatureEnum, FeatureLimit> Limits);

public class ServiceTierIndex(IServiceScopeFactory scopeFactory) : IndexBase<ServiceTierEnum, ServiceTierIndexItem>(scopeFactory)
{
    public override string Name => nameof(ServiceTierIndex);

    protected override async Task<IReadOnlyDictionary<ServiceTierEnum, ServiceTierIndexItem>> LoadAsync(CampusDbContext dbContext, CancellationToken cancellationToken)
    {
        var tiers = await dbContext.ServiceTiers
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.Name,
                Limits = x.Limits
                    .Select(l => new FeatureLimit(l.FeatureId, l.Feature!.Kind, l.Feature.Period, l.IsEnabled, l.Limit))
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return tiers.ToDictionary(
            x => x.Id,
            x => new ServiceTierIndexItem(x.Id, x.Name, x.Limits.ToDictionary(l => l.Feature)));
    }
}

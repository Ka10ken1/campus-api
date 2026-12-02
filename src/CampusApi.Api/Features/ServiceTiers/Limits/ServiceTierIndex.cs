using CampusApi.Api.Common.Indexes;
using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.ServiceTiers.Limits;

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

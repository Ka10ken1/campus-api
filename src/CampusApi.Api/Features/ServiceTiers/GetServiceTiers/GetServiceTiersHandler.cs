using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.ServiceTiers.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.ServiceTiers.GetServiceTiers;

public class GetServiceTiersHandler(CampusDbContext dbContext) : IQueryHandler<GetServiceTiersQuery, List<ServiceTierResponse>>
{
    public Task<List<ServiceTierResponse>> Handle(GetServiceTiersQuery query, CancellationToken cancellationToken)
    {
        return dbContext.ServiceTiers
            .OrderBy(x => x.Id)
            .Select(x => new ServiceTierResponse
            {
                Id = x.Id,
                Name = x.Name,
                Limits = x.Limits
                    .OrderBy(l => l.FeatureId)
                    .Select(l => new ServiceTierLimitResponse
                    {
                        Feature = l.FeatureId,
                        Name = l.Feature!.Name,
                        Description = l.Feature.Description,
                        Kind = l.Feature.Kind,
                        Period = l.Feature.Period,
                        IsEnabled = l.IsEnabled,
                        Limit = l.Limit
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }
}

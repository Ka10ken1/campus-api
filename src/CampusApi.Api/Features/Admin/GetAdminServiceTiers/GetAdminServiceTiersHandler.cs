using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.GetAdminServiceTiers;

public class GetAdminServiceTiersHandler(CampusDbContext dbContext) : IQueryHandler<GetAdminServiceTiersQuery, List<AdminServiceTierResponse>>
{
    public Task<List<AdminServiceTierResponse>> Handle(GetAdminServiceTiersQuery query, CancellationToken cancellationToken)
    {
        return dbContext.ServiceTiers
            .IgnoreQueryFilters()
            .OrderBy(x => x.Id)
            .Select(x => new AdminServiceTierResponse
            {
                Id = x.Id,
                Name = x.Name,
                Limits = x.Limits
                    .OrderBy(l => l.FeatureId)
                    .Select(l => new AdminServiceTierLimitResponse
                    {
                        ServiceTier = l.ServiceTierId,
                        Feature = l.FeatureId,
                        Name = l.Feature!.Name,
                        Kind = l.Feature.Kind,
                        Period = l.Feature.Period,
                        IsEnabled = l.IsEnabled,
                        Limit = l.Limit,
                        UpdatedAt = l.UpdatedAt,
                        UpdatedByUser = l.UpdatedByUser == null ? null : new AdminUserResponse
                        {
                            Id = l.UpdatedByUser.Id,
                            DisplayName = l.UpdatedByUser.DisplayName
                        }
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }
}

using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.StudyPlans.Shared;

public class ActiveStudyPlansCounter(
    CampusDbContext dbContext
) : IFeatureCounter
{
    public FeatureEnum Feature => FeatureEnum.ActiveStudyPlans;

    public Task<long> CountAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.StudyPlans.LongCountAsync(x => x.OwnerUserId == userId && x.CompletedAt == null && x.ArchivedAt == null, cancellationToken);
}

using CampusApi.Api.Common.ServiceTiers;
using CampusApi.Data;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.StudyPlans;

public class ActiveStudyPlansCounter(
    CampusDbContext dbContext
) : IFeatureCounter
{
    public FeatureEnum Feature => FeatureEnum.ActiveStudyPlans;

    public Task<long> CountAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.StudyPlans.LongCountAsync(x => x.OwnerUserId == userId && x.CompletedAt == null && x.ArchivedAt == null, cancellationToken);
}

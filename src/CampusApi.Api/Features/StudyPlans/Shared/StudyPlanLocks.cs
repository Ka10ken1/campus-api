using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Domain.StudyPlans;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.StudyPlans.Shared;

public interface IStudyPlanLocks
{
    Task<HashSet<Guid>> GetLockedPlanIdsAsync(Guid userId, CancellationToken cancellationToken);

    Task EnsureEditableAsync(StudyPlan plan, CancellationToken cancellationToken);
}

public class StudyPlanLocks(
    CampusDbContext dbContext,
    IServiceTierLimits serviceTierLimits
) : IStudyPlanLocks
{
    public async Task<HashSet<Guid>> GetLockedPlanIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var limit = await ActivePlanLimitAsync(userId, cancellationToken);

        return await StudyPlanLocking.LockedPlanIdsAsync(dbContext.StudyPlans.Where(x => x.OwnerUserId == userId), limit, cancellationToken);
    }

    public async Task EnsureEditableAsync(StudyPlan plan, CancellationToken cancellationToken)
    {
        StudyPlanRules.EnsureNotFinished(plan);

        var limit = await ActivePlanLimitAsync(plan.OwnerUserId, cancellationToken);
        var locked = await StudyPlanLocking.LockedPlanIdsAsync(dbContext.StudyPlans.Where(x => x.OwnerUserId == plan.OwnerUserId), limit, cancellationToken);

        if (locked.Contains(plan.Id))
        {
            throw new ServiceTierLimitException(
                FeatureEnum.ActiveStudyPlans,
                limit,
                null,
                "This plan is read-only because you have more active plans than your service tier allows. Archive or complete a plan to unlock it.");
        }
    }

    private async Task<long?> ActivePlanLimitAsync(Guid userId, CancellationToken cancellationToken)
    {
        var limit = await serviceTierLimits.GetLimitAsync(userId, FeatureEnum.ActiveStudyPlans, cancellationToken);

        return limit.IsEnabled ? limit.Limit : 0;
    }
}

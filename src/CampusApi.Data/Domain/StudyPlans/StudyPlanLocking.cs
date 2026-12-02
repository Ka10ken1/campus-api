using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Data.Domain.StudyPlans;

public static class StudyPlanLocking
{
    public static async Task<HashSet<Guid>> LockedPlanIdsAsync(IQueryable<StudyPlan> ownerPlans, long? activePlanLimit, CancellationToken cancellationToken)
    {
        if (activePlanLimit is not { } limit)
        {
            return [];
        }

        var locked = await ownerPlans
            .Where(x => x.CompletedAt == null && x.ArchivedAt == null)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((int)Math.Clamp(limit, 0, int.MaxValue))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        return locked.ToHashSet();
    }
}

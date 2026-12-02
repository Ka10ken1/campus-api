using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.StudyPlans.Shared;

public interface IStudyPlanProgressReader
{
    Task<Dictionary<Guid, StudyPlanProgress.Result>> ReadAsync(IReadOnlyCollection<StudyPlan> plans, CancellationToken cancellationToken);
}

public class StudyPlanProgressReader(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IStudyPlanLocks studyPlanLocks
) : IStudyPlanProgressReader
{
    public async Task<Dictionary<Guid, StudyPlanProgress.Result>> ReadAsync(IReadOnlyCollection<StudyPlan> plans, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var planIds = plans.Select(x => x.Id).ToList();
        var since = DateOnly.FromDateTime(now.UtcDateTime).AddDays(-StudyPlanProgress.LookbackDays - 1);

        var topics = await dbContext.StudyPlanTopics
            .Where(x => planIds.Contains(x.StudyPlanId))
            .Select(x => new
            {
                x.StudyPlanId,
                Topic = new StudyPlanProgress.Topic(x.Id, x.Title, x.OrderIndex, x.Confidence, x.EstimatedMinutes, x.LastStudiedOn)
            })
            .ToListAsync(cancellationToken);

        var entries = await dbContext.StudyPlanEntries
            .Where(x => planIds.Contains(x.StudyPlanId) && x.StudiedOn >= since)
            .Select(x => new { x.StudyPlanId, Entry = new StudyPlanProgress.Entry(x.StudiedOn, x.Minutes) })
            .ToListAsync(cancellationToken);

        var locked = new HashSet<Guid>();

        foreach (var ownerUserId in plans.Select(x => x.OwnerUserId).Distinct())
        {
            locked.UnionWith(await studyPlanLocks.GetLockedPlanIdsAsync(ownerUserId, cancellationToken));
        }

        var topicsByPlan = topics.ToLookup(x => x.StudyPlanId, x => x.Topic);
        var entriesByPlan = entries.ToLookup(x => x.StudyPlanId, x => x.Entry);

        return plans.ToDictionary(
            x => x.Id,
            x => StudyPlanProgress.Calculate(x, topicsByPlan[x.Id].ToList(), entriesByPlan[x.Id].ToList(), now, locked.Contains(x.Id)));
    }
}

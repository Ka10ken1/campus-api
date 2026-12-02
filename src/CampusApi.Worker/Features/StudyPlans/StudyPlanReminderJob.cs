using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.Data.Domain.ServiceTiers;
using CampusApi.Data.Domain.StudyPlans;
using CampusApi.Worker.PushNotifications;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Worker.Features.StudyPlans;

public class StudyPlanReminderJob(
    CampusDbContext dbContext,
    IPushNotificationSender pushNotificationSender,
    TimeProvider timeProvider
)
{
    public const string JobId = "study-plan-reminders";

    private const int BatchSize = 500;

    private static readonly TimeSpan MaxLateness = TimeSpan.FromHours(2);

    [DisableConcurrentExecution(60)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var due = await dbContext.StudyPlans
            .Where(x => x.NextReminderAt != null && x.NextReminderAt <= now)
            .Where(x => !x.OwnerUser!.IsDeactivated && x.OwnerUser.SuspendedAt == null && x.OwnerUser.DeletedOn == null)
            .OrderBy(x => x.NextReminderAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        var lockedPlanIds = new HashSet<Guid>();

        foreach (var ownerUserId in due.Select(x => x.OwnerUserId).Distinct())
        {
            lockedPlanIds.UnionWith(await LockedPlanIdsAsync(ownerUserId, now, cancellationToken));
        }

        foreach (var plan in due)
        {
            var today = StudyPlanSchedule.Today(TimeZoneInfo.FindSystemTimeZoneById(plan.TimeZoneId), now);

            var minutesToday = await dbContext.StudyPlanEntries
                .Where(x => x.StudyPlanId == plan.Id && x.StudiedOn == today)
                .SumAsync(x => x.Minutes, cancellationToken);

            var minutesLeft = plan.MinutesPerDay - minutesToday;

            if (now - plan.NextReminderAt <= MaxLateness && minutesLeft > 0 && !lockedPlanIds.Contains(plan.Id))
            {
                var data = new Dictionary<string, string>
                {
                    ["type"] = "study_plan_reminder",
                    ["studyPlanId"] = plan.Id.ToString()
                };

                var message = new PushMessage(PushChannels.Reminders, plan.Title, Body(plan, today, minutesLeft, minutesToday > 0), data);

                await pushNotificationSender.SendAsync(new PushNotification([plan.OwnerUserId], message), cancellationToken);
            }

            plan.NextReminderAt = StudyPlanSchedule.NextReminderAt(plan, now);

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<HashSet<Guid>> LockedPlanIdsAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var tier = await EffectiveServiceTier.GetAsync(dbContext, userId, now, cancellationToken);

        var limit = await dbContext.ServiceTierLimits
            .Where(x => x.ServiceTierId == tier && x.FeatureId == FeatureEnum.ActiveStudyPlans)
            .Select(x => x.IsEnabled ? x.Limit : 0)
            .SingleAsync(cancellationToken);

        return await StudyPlanLocking.LockedPlanIdsAsync(dbContext.StudyPlans.Where(x => x.OwnerUserId == userId), limit, cancellationToken);
    }

    private static string Body(StudyPlan plan, DateOnly today, int minutesLeft, bool startedToday)
    {
        var time = startedToday ? $"{minutesLeft} min left today" : $"{minutesLeft} min of study today";

        if (plan.Kind != StudyPlanKindEnum.Exam || plan.ExamDate is not { } examDate)
        {
            return $"Time to study: {time}.";
        }

        var days = examDate.DayNumber - today.DayNumber;

        return days == 1 ? $"Exam tomorrow: {time}." : $"Exam in {days} days: {time}.";
    }
}

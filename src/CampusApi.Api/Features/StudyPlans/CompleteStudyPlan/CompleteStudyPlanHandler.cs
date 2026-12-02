using CampusApi.Data.Domain.StudyPlans;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.CompleteStudyPlan;

public class CompleteStudyPlanHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanProgressReader progressReader
) : ICommandHandler<CompleteStudyPlanCommand, StudyPlanResponse>
{
    public async Task<StudyPlanResponse> Handle(CompleteStudyPlanCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var plan = await dbContext.StudyPlans
            .SingleOrDefaultAsync(x => x.Id == command.PlanId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(plan, nameof(StudyPlan), command.PlanId);

        StudyPlanRules.EnsureNotFinished(plan);

        plan.CompletedAt = now;

        plan.NextReminderAt = StudyPlanSchedule.NextReminderAt(plan, now);
        plan.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        var progress = (await progressReader.ReadAsync([plan], cancellationToken))[plan.Id];

        return new StudyPlanResponse
        {
            Id = plan.Id,
            Kind = plan.Kind,
            Title = plan.Title,
            Notes = plan.Notes,
            ExamDate = plan.ExamDate,
            StudyWeekdays = StudyPlanRules.FromWeekdays(plan.StudyWeekdays),
            MinutesPerDay = plan.MinutesPerDay,
            TimeZoneId = plan.TimeZoneId,
            ReminderTime = plan.ReminderTime,
            CompletedAt = plan.CompletedAt,
            ArchivedAt = plan.ArchivedAt,
            IsLocked = progress.IsLocked,
            Progress = progress.Progress,
            CreatedAt = plan.CreatedAt,
            UpdatedAt = plan.UpdatedAt
        };
    }
}

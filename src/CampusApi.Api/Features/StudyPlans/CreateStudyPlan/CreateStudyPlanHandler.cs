using CampusApi.Data.Domain.StudyPlans;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlan;

public class CreateStudyPlanHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanProgressReader progressReader
) : ICommandHandler<CreateStudyPlanCommand, StudyPlanResponse>
{
    public async Task<StudyPlanResponse> Handle(CreateStudyPlanCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var data = StudyPlanRules.Validate(
            command.Kind,
            command.Title,
            command.Notes,
            command.ExamDate,
            command.StudyWeekdays,
            command.MinutesPerDay,
            command.TimeZoneId,
            command.ReminderTime,
            currentExamDate: null,
            now);

        var plan = new StudyPlan
        {
            Id = Guid.CreateVersion7(now),
            OwnerUserId = currentUser.UserId,
            MediaStoreId = Guid.NewGuid(),
            Kind = data.Kind,
            Title = data.Title,
            Notes = data.Notes,
            ExamDate = data.ExamDate,
            StudyWeekdays = data.StudyWeekdays,
            MinutesPerDay = data.MinutesPerDay,
            TimeZoneId = data.TimeZoneId,
            ReminderTime = data.ReminderTime,
            CreatedAt = now,
            UpdatedAt = now
        };

        plan.NextReminderAt = StudyPlanSchedule.NextReminderAt(plan, now);

        dbContext.StudyPlans.Add(plan);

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

using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlans;

public class GetStudyPlansHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IStudyPlanProgressReader progressReader
) : IQueryHandler<GetStudyPlansQuery, List<StudyPlanResponse>>
{
    public async Task<List<StudyPlanResponse>> Handle(GetStudyPlansQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var plans = dbContext.StudyPlans.AsNoTracking().Where(x => x.OwnerUserId == userId);

        plans = query.Status switch
        {
            StudyPlanStatus.Active => plans.Where(x => x.CompletedAt == null && x.ArchivedAt == null),
            StudyPlanStatus.Completed => plans.Where(x => x.CompletedAt != null && x.ArchivedAt == null),
            StudyPlanStatus.Archived => plans.Where(x => x.ArchivedAt != null),
            StudyPlanStatus.All => plans,
            _ => throw new BadRequestException("Unknown study plan status.")
        };

        var items = await plans
            .OrderBy(x => x.ArchivedAt != null)
            .ThenBy(x => x.CompletedAt != null)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var progress = await progressReader.ReadAsync(items, cancellationToken);

        return items
            .Select(x => new StudyPlanResponse
            {
                Id = x.Id,
                Kind = x.Kind,
                Title = x.Title,
                Notes = x.Notes,
                ExamDate = x.ExamDate,
                StudyWeekdays = StudyPlanRules.FromWeekdays(x.StudyWeekdays),
                MinutesPerDay = x.MinutesPerDay,
                TimeZoneId = x.TimeZoneId,
                ReminderTime = x.ReminderTime,
                CompletedAt = x.CompletedAt,
                ArchivedAt = x.ArchivedAt,
                IsLocked = progress[x.Id].IsLocked,
                Progress = progress[x.Id].Progress,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToList();
    }
}

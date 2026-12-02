using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Data.Domain.StudyPlans;

public static class StudyPlanSchedule
{
    public static DateOnly Today(TimeZoneInfo timeZone, DateTimeOffset now) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);

    public static StudyWeekdaysEnum ToWeekday(DayOfWeek day) =>
        day == DayOfWeek.Sunday ? StudyWeekdaysEnum.Sunday : (StudyWeekdaysEnum)(1 << ((int)day - 1));

    public static bool IsStudyDay(StudyPlan plan, DateOnly date) =>
        plan.StudyWeekdays.HasFlag(ToWeekday(date.DayOfWeek))
        && (plan.Kind != StudyPlanKindEnum.Exam || plan.ExamDate is null || date < plan.ExamDate);

    public static DateTimeOffset? NextReminderAt(StudyPlan plan, DateTimeOffset now)
    {
        if (plan.ReminderTime is not { } reminderTime || plan.CompletedAt is not null || plan.ArchivedAt is not null)
        {
            return null;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(plan.TimeZoneId);
        var today = Today(timeZone, now);

        for (var offset = 0; offset <= 7; offset++)
        {
            var date = today.AddDays(offset);

            if (plan.Kind == StudyPlanKindEnum.Exam && date >= plan.ExamDate)
            {
                return null;
            }

            if (!IsStudyDay(plan, date))
            {
                continue;
            }

            var local = date.ToDateTime(reminderTime, DateTimeKind.Unspecified);

            if (timeZone.IsInvalidTime(local))
            {
                local = local.AddHours(1);
            }

            var at = new DateTimeOffset(local, timeZone.GetUtcOffset(local)).ToUniversalTime();

            if (at > now)
            {
                return at;
            }
        }

        return null;
    }
}

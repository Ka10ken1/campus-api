using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.Data.Domain.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.Shared;

public static class StudyPlanProgress
{
    public const int DefaultTopicMinutes = 60;
    public const int ReviewMinutes = 30;
    public const int MinTopicMinutes = 15;
    public const int MaxTopicsPerDay = 3;
    public const int ReviewWindowStudyDays = 3;
    public const int MaxCatchUpFactor = 2;
    public const int LookbackDays = 366;

    public record Topic(Guid Id, string Title, int OrderIndex, StudyPlanTopicConfidenceEnum Confidence, int? EstimatedMinutes, DateOnly? LastStudiedOn);

    public record Entry(DateOnly StudiedOn, int Minutes);

    public record Result(bool IsLocked, StudyPlanProgressResponse Progress, StudyPlanTodayResponse Today);

    public static Result Calculate(StudyPlan plan, IReadOnlyCollection<Topic> topics, IReadOnlyCollection<Entry> entries, DateTimeOffset now, bool isLocked = false)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(plan.TimeZoneId);
        var today = StudyPlanSchedule.Today(timeZone, now);
        var start = StudyPlanSchedule.Today(timeZone, plan.CreatedAt);
        var isExam = plan.Kind == StudyPlanKindEnum.Exam;
        var examDate = plan.ExamDate ?? DateOnly.MaxValue;
        var active = plan.CompletedAt is null && plan.ArchivedAt is null && !isLocked;

        var minutesByDate = entries
            .GroupBy(x => x.StudiedOn)
            .ToDictionary(x => x.Key, x => x.Sum(e => e.Minutes));

        int MinutesOn(DateOnly date) => minutesByDate.GetValueOrDefault(date);
        bool IsStudyDay(DateOnly date) => StudyPlanSchedule.IsStudyDay(plan, date);

        int StudyDaysBetween(DateOnly from, DateOnly to)
        {
            var count = 0;

            for (var date = from; date <= to; date = date.AddDays(1))
            {
                if (IsStudyDay(date))
                {
                    count++;
                }
            }

            return count;
        }

        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var weekEnd = weekStart.AddDays(6);
        var plannedWeekFrom = weekStart > start ? weekStart : start;
        var plannedSessionsThisWeek = StudyDaysBetween(plannedWeekFrom, weekEnd);
        var minutesThisWeek = minutesByDate.Where(x => x.Key >= weekStart && x.Key <= today).Sum(x => x.Value);
        var sessionsThisWeek = minutesByDate.Count(x => x.Key >= weekStart && x.Key <= today && x.Value > 0);

        var behindFrom = isExam ? start : plannedWeekFrom;
        var lookbackStart = today.AddDays(-LookbackDays);

        if (behindFrom < lookbackStart)
        {
            behindFrom = lookbackStart;
        }

        var expectedMinutes = StudyDaysBetween(behindFrom, today.AddDays(-1)) * plan.MinutesPerDay;
        var loggedMinutes = minutesByDate.Where(x => x.Key >= behindFrom && x.Key <= today).Sum(x => x.Value);
        var daysBehind = active ? Math.Max(0, expectedMinutes - loggedMinutes) / plan.MinutesPerDay : 0;

        var remainingMinutes = topics.Sum(Need);
        var examPassed = isExam && today >= examDate;

        int? daysLeft = isExam ? Math.Max(0, examDate.DayNumber - today.DayNumber) : null;
        int? studyDaysLeft = isExam ? (examPassed ? 0 : StudyDaysBetween(today, examDate.AddDays(-1))) : null;
        int? requiredMinutesPerDay = studyDaysLeft is > 0 ? (int)Math.Ceiling(remainingMinutes / (double)studyDaysLeft.Value) : null;

        var status = examPassed
            ? StudyPlanScheduleStatus.ExamPassed
            : isExam && remainingMinutes > (studyDaysLeft ?? 0) * plan.MinutesPerDay
                ? StudyPlanScheduleStatus.NotEnoughTime
                : daysBehind > 0
                    ? StudyPlanScheduleStatus.Behind
                    : StudyPlanScheduleStatus.OnTrack;

        var minutesToday = MinutesOn(today);
        var isStudyDayToday = active && IsStudyDay(today);

        var progress = new StudyPlanProgressResponse
        {
            Today = today,
            IsStudyDay = isStudyDayToday,
            Status = status,
            DaysBehind = daysBehind,
            DaysLeft = daysLeft,
            StudyDaysLeft = studyDaysLeft,
            RemainingMinutes = remainingMinutes,
            RequiredMinutesPerDay = requiredMinutesPerDay,
            MinutesToday = minutesToday,
            MinutesThisWeek = minutesThisWeek,
            PlannedMinutesThisWeek = plannedSessionsThisWeek * plan.MinutesPerDay,
            SessionsThisWeek = sessionsThisWeek,
            PlannedSessionsThisWeek = plannedSessionsThisWeek,
            CurrentStreak = Streak(today, start, MinutesOn, IsStudyDay),
            Confidence = new StudyPlanConfidenceCountsResponse
            {
                NotStarted = topics.Count(x => x.Confidence == StudyPlanTopicConfidenceEnum.NotStarted),
                Shaky = topics.Count(x => x.Confidence == StudyPlanTopicConfidenceEnum.Shaky),
                Okay = topics.Count(x => x.Confidence == StudyPlanTopicConfidenceEnum.Okay),
                Confident = topics.Count(x => x.Confidence == StudyPlanTopicConfidenceEnum.Confident)
            }
        };

        if (!isStudyDayToday)
        {
            return new Result(isLocked, progress, new StudyPlanTodayResponse { PlannedMinutes = 0, RemainingMinutes = 0, IncludesCatchUp = false, Topics = [] });
        }

        var budget = plan.MinutesPerDay;

        if (isExam)
        {
            budget = Math.Clamp(requiredMinutesPerDay ?? 0, plan.MinutesPerDay, plan.MinutesPerDay * MaxCatchUpFactor);

            if (remainingMinutes > 0 && remainingMinutes < budget)
            {
                budget = Math.Max(remainingMinutes, MinTopicMinutes);
            }
        }

        var reviewWindow = isExam && studyDaysLeft <= ReviewWindowStudyDays;
        var todayTopics = PickTopics(topics, budget, isExam, reviewWindow);
        var plannedMinutes = todayTopics.Sum(x => x.Minutes);

        return new Result(isLocked, progress, new StudyPlanTodayResponse
        {
            PlannedMinutes = plannedMinutes,
            RemainingMinutes = Math.Max(0, plannedMinutes - minutesToday),
            IncludesCatchUp = plannedMinutes > plan.MinutesPerDay,
            Topics = todayTopics
        });
    }

    public static int Need(Topic topic)
    {
        var factor = topic.Confidence switch
        {
            StudyPlanTopicConfidenceEnum.NotStarted => 1.0,
            StudyPlanTopicConfidenceEnum.Shaky => 0.6,
            StudyPlanTopicConfidenceEnum.Okay => 0.3,
            _ => 0.0
        };

        return RoundUp((int)Math.Ceiling((topic.EstimatedMinutes ?? DefaultTopicMinutes) * factor));
    }

    private static List<StudyPlanTodayTopicResponse> PickTopics(IReadOnlyCollection<Topic> topics, int budget, bool isExam, bool reviewWindow)
    {
        var open = topics.Where(x => x.Confidence != StudyPlanTopicConfidenceEnum.Confident);

        var ordered = (isExam, reviewWindow) switch
        {
            (true, true) => open
                .OrderBy(x => x.Confidence == StudyPlanTopicConfidenceEnum.NotStarted ? 1 : 0)
                .ThenBy(x => x.Confidence)
                .ThenBy(x => x.OrderIndex),
            (true, false) => open.OrderBy(x => x.OrderIndex),
            _ => open
                .OrderBy(x => x.LastStudiedOn ?? DateOnly.MinValue)
                .ThenBy(x => x.OrderIndex)
        };

        var candidates = ordered
            .Select(x => (Topic: x, Minutes: Need(x), IsReview: reviewWindow && x.Confidence != StudyPlanTopicConfidenceEnum.NotStarted))
            .ToList();

        if (candidates.Count == 0)
        {
            candidates = topics
                .OrderBy(x => x.LastStudiedOn ?? DateOnly.MinValue)
                .ThenBy(x => x.OrderIndex)
                .Select(x => (Topic: x, Minutes: ReviewMinutes, IsReview: true))
                .ToList();
        }

        var picked = new List<StudyPlanTodayTopicResponse>();
        var left = budget;

        foreach (var (topic, need, isReview) in candidates)
        {
            if (picked.Count == MaxTopicsPerDay || left < MinTopicMinutes)
            {
                break;
            }

            var minutes = Math.Min(need, left);

            if (minutes < MinTopicMinutes && picked.Count > 0)
            {
                break;
            }

            minutes = Math.Max(minutes, MinTopicMinutes);

            picked.Add(new StudyPlanTodayTopicResponse
            {
                TopicId = topic.Id,
                Title = topic.Title,
                Minutes = minutes,
                IsReview = isReview
            });

            left -= minutes;
        }

        return picked;
    }

    private static int Streak(DateOnly today, DateOnly start, Func<DateOnly, int> minutesOn, Func<DateOnly, bool> isStudyDay)
    {
        var streak = 0;
        var date = minutesOn(today) > 0 ? today : today.AddDays(-1);
        var stop = today.AddDays(-LookbackDays);

        while (date >= stop && date >= start)
        {
            if (minutesOn(date) > 0)
            {
                streak++;
            }
            else if (isStudyDay(date))
            {
                break;
            }

            date = date.AddDays(-1);
        }

        return streak;
    }

    private static int RoundUp(int minutes) => (minutes + 4) / 5 * 5;
}

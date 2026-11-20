namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanProgressResponse
{
    public required DateOnly Today { get; init; }
    public required bool IsStudyDay { get; init; }
    public required StudyPlanScheduleStatus Status { get; init; }
    public required int DaysBehind { get; init; }
    public int? DaysLeft { get; init; }
    public int? StudyDaysLeft { get; init; }
    public required int RemainingMinutes { get; init; }
    public int? RequiredMinutesPerDay { get; init; }
    public required int MinutesToday { get; init; }
    public required int MinutesThisWeek { get; init; }
    public required int PlannedMinutesThisWeek { get; init; }
    public required int SessionsThisWeek { get; init; }
    public required int PlannedSessionsThisWeek { get; init; }
    public required int CurrentStreak { get; init; }
    public required StudyPlanConfidenceCountsResponse Confidence { get; init; }
}

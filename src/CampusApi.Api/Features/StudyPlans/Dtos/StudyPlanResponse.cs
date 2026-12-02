using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanResponse
{
    public required Guid Id { get; init; }
    public required StudyPlanKindEnum Kind { get; init; }
    public required string Title { get; init; }
    public string? Notes { get; init; }
    public DateOnly? ExamDate { get; init; }
    public required List<DayOfWeek> StudyWeekdays { get; init; }
    public required int MinutesPerDay { get; init; }
    public required string TimeZoneId { get; init; }
    public TimeOnly? ReminderTime { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public DateTimeOffset? ArchivedAt { get; init; }
    public required bool IsLocked { get; init; }
    public required StudyPlanProgressResponse Progress { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}

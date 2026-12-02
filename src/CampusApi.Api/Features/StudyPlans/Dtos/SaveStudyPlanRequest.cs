using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanRequest(
    StudyPlanKindEnum Kind,
    string? Title,
    string? Notes,
    DateOnly? ExamDate,
    List<DayOfWeek>? StudyWeekdays,
    int MinutesPerDay,
    string? TimeZoneId,
    TimeOnly? ReminderTime);

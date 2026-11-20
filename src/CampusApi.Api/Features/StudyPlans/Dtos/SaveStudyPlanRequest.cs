using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanRequest(
    StudyPlanKind Kind,
    string? Title,
    string? Notes,
    DateOnly? ExamDate,
    List<DayOfWeek>? StudyWeekdays,
    int MinutesPerDay,
    string? TimeZoneId,
    TimeOnly? ReminderTime);

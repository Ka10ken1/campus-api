using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlan;

public record UpdateStudyPlanCommand(
    Guid PlanId,
    StudyPlanKind Kind,
    string? Title,
    string? Notes,
    DateOnly? ExamDate,
    List<DayOfWeek>? StudyWeekdays,
    int MinutesPerDay,
    string? TimeZoneId,
    TimeOnly? ReminderTime) : ICommand<StudyPlanResponse>;

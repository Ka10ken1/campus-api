using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlan;

public record CreateStudyPlanCommand(
    StudyPlanKindEnum Kind,
    string? Title,
    string? Notes,
    DateOnly? ExamDate,
    List<DayOfWeek>? StudyWeekdays,
    int MinutesPerDay,
    string? TimeZoneId,
    TimeOnly? ReminderTime) : ICommand<StudyPlanResponse>;

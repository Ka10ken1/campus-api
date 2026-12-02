using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanTopic;

public record CreateStudyPlanTopicCommand(
    Guid PlanId,
    string? Title,
    string? Notes,
    StudyPlanTopicConfidenceEnum? Confidence,
    int? EstimatedMinutes) : ICommand<StudyPlanTopicResponse>;

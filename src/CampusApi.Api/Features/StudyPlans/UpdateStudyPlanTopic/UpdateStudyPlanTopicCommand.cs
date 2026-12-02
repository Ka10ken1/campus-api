using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlanTopic;

public record UpdateStudyPlanTopicCommand(
    Guid PlanId,
    Guid TopicId,
    string? Title,
    string? Notes,
    StudyPlanTopicConfidenceEnum? Confidence,
    int? EstimatedMinutes) : ICommand<StudyPlanTopicResponse>;

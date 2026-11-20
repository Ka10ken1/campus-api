using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlanTopic;

public record UpdateStudyPlanTopicCommand(
    Guid PlanId,
    Guid TopicId,
    string? Title,
    string? Notes,
    StudyPlanTopicConfidence? Confidence,
    int? EstimatedMinutes) : ICommand<StudyPlanTopicResponse>;

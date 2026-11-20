using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanTopic;

public record CreateStudyPlanTopicCommand(
    Guid PlanId,
    string? Title,
    string? Notes,
    StudyPlanTopicConfidence? Confidence,
    int? EstimatedMinutes) : ICommand<StudyPlanTopicResponse>;

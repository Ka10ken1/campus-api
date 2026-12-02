using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanTopicRequest(
    string? Title,
    string? Notes,
    StudyPlanTopicConfidenceEnum? Confidence,
    int? EstimatedMinutes);

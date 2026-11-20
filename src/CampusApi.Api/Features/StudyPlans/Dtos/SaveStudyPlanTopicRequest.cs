using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanTopicRequest(
    string? Title,
    string? Notes,
    StudyPlanTopicConfidence? Confidence,
    int? EstimatedMinutes);

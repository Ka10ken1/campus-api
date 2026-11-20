using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanQuestionRequest(
    StudyPlanQuestionType Type,
    string? Title,
    string? Explanation,
    List<SaveStudyPlanQuestionAnswerRequest>? Answers);

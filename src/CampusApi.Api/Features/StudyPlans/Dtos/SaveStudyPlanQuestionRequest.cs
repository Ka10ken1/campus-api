using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanQuestionRequest(
    StudyPlanQuestionTypeEnum Type,
    string? Title,
    string? Explanation,
    List<SaveStudyPlanQuestionAnswerRequest>? Answers);

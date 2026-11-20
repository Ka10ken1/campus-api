namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record SaveStudyPlanQuestionAnswerRequest(
    Guid? Id,
    string? Text,
    Guid? FileId,
    string? Url,
    bool IsCorrect);

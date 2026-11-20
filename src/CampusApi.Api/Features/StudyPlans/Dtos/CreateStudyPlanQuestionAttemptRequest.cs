namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record CreateStudyPlanQuestionAttemptRequest(
    List<Guid>? AnswerIds,
    string? ResponseText,
    Guid? ResponseFileId,
    string? ResponseUrl,
    bool? IsCorrect);

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanQuestionAttemptResponse
{
    public required Guid Id { get; init; }
    public required Guid QuestionId { get; init; }
    public required bool IsCorrect { get; init; }
    public string? ResponseText { get; init; }
    public StudyPlanFileResponse? ResponseFile { get; init; }
    public string? ResponseUrl { get; init; }
    public required List<Guid> SelectedAnswerIds { get; init; }
    public required DateTimeOffset AttemptedAt { get; init; }
}

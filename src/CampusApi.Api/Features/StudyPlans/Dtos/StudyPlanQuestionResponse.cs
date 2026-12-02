using CampusApi.Data.Enums.StudyPlans;


namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanQuestionResponse
{
    public required Guid Id { get; init; }
    public required Guid TopicId { get; init; }
    public required StudyPlanQuestionTypeEnum Type { get; init; }
    public required string Title { get; init; }
    public string? Explanation { get; init; }
    public required int OrderIndex { get; init; }
    public required List<StudyPlanQuestionAnswerResponse> Answers { get; init; }
    public required int AttemptCount { get; init; }
    public required int CorrectAttemptCount { get; init; }
    public DateTimeOffset? LastAttemptedAt { get; init; }
    public bool? LastAttemptCorrect { get; init; }
}

public record StudyPlanQuestionAnswerResponse
{
    public required Guid Id { get; init; }
    public string? Text { get; init; }
    public StudyPlanFileResponse? File { get; init; }
    public string? Url { get; init; }
    public required bool IsCorrect { get; init; }
    public required int OrderIndex { get; init; }
}

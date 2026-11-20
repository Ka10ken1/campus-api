namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanTodayResponse
{
    public required int PlannedMinutes { get; init; }
    public required int RemainingMinutes { get; init; }
    public required bool IncludesCatchUp { get; init; }
    public required List<StudyPlanTodayTopicResponse> Topics { get; init; }
}

public record StudyPlanTodayTopicResponse
{
    public required Guid TopicId { get; init; }
    public required string Title { get; init; }
    public required int Minutes { get; init; }
    public required bool IsReview { get; init; }
}

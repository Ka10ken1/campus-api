namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanDetailsResponse
{
    public required StudyPlanResponse Plan { get; init; }
    public required StudyPlanTodayResponse Today { get; init; }
    public required List<StudyPlanTopicResponse> Topics { get; init; }
}

namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanConfidenceCountsResponse
{
    public required int NotStarted { get; init; }
    public required int Shaky { get; init; }
    public required int Okay { get; init; }
    public required int Confident { get; init; }
}

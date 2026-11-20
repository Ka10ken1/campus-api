namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanEntryResponse
{
    public required Guid Id { get; init; }
    public required DateOnly StudiedOn { get; init; }
    public required int Minutes { get; init; }
    public required List<Guid> TopicIds { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

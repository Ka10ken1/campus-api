namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanAttachmentResponse
{
    public required Guid Id { get; init; }
    public required StudyPlanFileResponse File { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

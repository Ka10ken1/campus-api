using CampusApi.Data.Enums.StudyPlans;


namespace CampusApi.Api.Features.StudyPlans.Dtos;

public record StudyPlanTopicResponse
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public string? Notes { get; init; }
    public required int OrderIndex { get; init; }
    public required StudyPlanTopicConfidenceEnum Confidence { get; init; }
    public int? EstimatedMinutes { get; init; }
    public DateOnly? LastStudiedOn { get; init; }
    public required int QuestionCount { get; init; }
    public required List<StudyPlanAttachmentResponse> Attachments { get; init; }
}

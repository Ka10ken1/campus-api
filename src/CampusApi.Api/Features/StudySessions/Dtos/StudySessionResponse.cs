using CampusApi.Data.Enums.Calendar;


namespace CampusApi.Api.Features.StudySessions.Dtos;

public record StudySessionResponse
{
    public required Guid Id { get; init; }
    public required Guid ConversationId { get; init; }
    public required Guid CreatedById { get; init; }
    public required string Title { get; init; }
    public string? Location { get; init; }
    public string? OnlineUrl { get; init; }
    public required DateTimeOffset StartsAt { get; init; }
    public required DateTimeOffset EndsAt { get; init; }
    public required bool IsCanceled { get; init; }
    public RsvpStatusEnum? MyStatus { get; init; }
    public required List<StudySessionParticipantResponse> Participants { get; init; }
}

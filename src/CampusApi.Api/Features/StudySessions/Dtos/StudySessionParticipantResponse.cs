using CampusApi.Data.Enums.Calendar;


namespace CampusApi.Api.Features.StudySessions.Dtos;

public record StudySessionParticipantResponse
{
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required RsvpStatusEnum Status { get; init; }
}

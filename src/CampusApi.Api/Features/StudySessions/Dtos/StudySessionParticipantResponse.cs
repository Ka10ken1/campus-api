using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.StudySessions.Dtos;

public record StudySessionParticipantResponse
{
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required RsvpStatus Status { get; init; }
}

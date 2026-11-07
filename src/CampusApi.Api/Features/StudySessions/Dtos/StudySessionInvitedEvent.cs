namespace CampusApi.Api.Features.StudySessions.Dtos;

public record StudySessionInvitedEvent
{
    public required Guid SessionId { get; init; }
}

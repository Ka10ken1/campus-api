namespace CampusApi.Messaging.Events;

public record UniversityEmailVerificationRequested
{
    public required string Email { get; init; }
    public required string Code { get; init; }
    public required int CodeLifetimeMinutes { get; init; }
}

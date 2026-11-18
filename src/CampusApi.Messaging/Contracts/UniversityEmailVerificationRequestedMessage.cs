namespace CampusApi.Messaging.Contracts;

public record UniversityEmailVerificationRequestedMessage
{
    public required string Email { get; init; }
    public required string Code { get; init; }
    public required DateTimeOffset CodeExpiresAt { get; init; }
}

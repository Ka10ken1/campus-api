namespace CampusApi.Api.Features.UniversityEmails.Dtos;

public record UniversityEmailResponse
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string UniversityName { get; init; }
    public required bool IsVerified { get; init; }
}

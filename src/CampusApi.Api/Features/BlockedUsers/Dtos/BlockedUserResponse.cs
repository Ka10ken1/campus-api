namespace CampusApi.Api.Features.BlockedUsers.Dtos;

public record BlockedUserResponse
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required DateTimeOffset BlockedAt { get; init; }
}

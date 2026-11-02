namespace CampusApi.Api.Features.ConnectionRequests.Dtos;

public record ConnectionResponse
{
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required DateTimeOffset ConnectedAt { get; init; }
}

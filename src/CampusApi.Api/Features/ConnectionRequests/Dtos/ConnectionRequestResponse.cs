using CampusApi.Data.Enums.Connections;


namespace CampusApi.Api.Features.ConnectionRequests.Dtos;

public record ConnectionRequestResponse
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
    public string? AvatarUrl { get; init; }
    public required ConnectionRequestStatusEnum Status { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RespondedAt { get; init; }
}

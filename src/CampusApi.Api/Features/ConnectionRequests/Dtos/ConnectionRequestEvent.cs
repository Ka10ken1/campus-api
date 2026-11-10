namespace CampusApi.Api.Features.ConnectionRequests.Dtos;

public record ConnectionRequestEvent
{
    public required Guid RequestId { get; init; }
    public required Guid UserId { get; init; }
    public required string DisplayName { get; init; }
}
